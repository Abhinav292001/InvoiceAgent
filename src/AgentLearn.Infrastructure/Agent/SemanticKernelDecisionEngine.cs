using AgentLearn.Application.Agent;
using AgentLearn.Application.Options;
using AgentLearn.Domain.Entities;
using AgentLearn.Domain.Enums;
using AgentLearn.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using System.Text.Json;

namespace AgentLearn.Infrastructure.Agent;

public sealed class SemanticKernelDecisionEngine(
    Kernel kernel,
    RuleBasedDecisionEngine fallback,
    IOptions<AgentOptions> options,
    IOptions<OpenAiOptions> openAiOptions,
    ILogger<SemanticKernelDecisionEngine> logger) : IDecisionEngine
{
    public async Task<MatchResult> DecideAsync(ReconciliationContext context, CancellationToken cancellationToken = default)
    {
        if (context.RemittanceEmail is null)
        {
            return await fallback.DecideAsync(context, cancellationToken);
        }

        if (string.IsNullOrWhiteSpace(openAiOptions.Value.ApiKey))
        {
            logger.LogInformation("OpenAI API key not configured; using rule-based decision engine.");
            return await fallback.DecideAsync(context, cancellationToken);
        }

        try
        {
            var rawText = context.RemittanceEmail.Body +
                          (context.RemittanceEmail.AttachmentText ?? string.Empty);

            var invoiceJson = JsonSerializer.Serialize(context.OpenInvoices.Select(i => new
            {
                i.InvoiceNumber,
                i.PayerName,
                i.OpenBalance,
                i.Currency
            }));

            var prompt = """
                You are an accounts receivable cash application agent.
                Parse the remittance advice and match payment to open invoices.
                Return ONLY valid JSON matching this schema:
                {
                  "decision": "MULTI_INVOICE_MATCH|SINGLE_INVOICE_MATCH|PARTIAL_MATCH|NO_MATCH|REVIEW_REQUIRED",
                  "confidence": 0-100,
                  "allocations": [{"invoiceNumber":"INV-1001","amount":1200.00}],
                  "rationale": "brief explanation"
                }

                Open invoices:
                """ + invoiceJson + """

                Remittance advice:
                """ + rawText;

            var executionSettings = new OpenAIPromptExecutionSettings
            {
                ResponseFormat = "json_object",
                Temperature = 0.1
            };

            var result = await kernel.InvokePromptAsync(
                prompt,
                new KernelArguments(executionSettings),
                cancellationToken: cancellationToken);

            var json = result.GetValue<string>() ?? "{}";
            var llmResult = JsonSerializer.Deserialize<LlmMatchResponse>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (llmResult is null)
                return await fallback.DecideAsync(context, cancellationToken);

            var remittance = RemittanceParser.Parse(rawText);
            context.ParsedRemittance = remittance;

            var allocations = llmResult.Allocations
                .Select(a => new MatchAllocation
                {
                    InvoiceNumber = a.InvoiceNumber,
                    Amount = a.Amount
                })
                .ToList();

            var agentOptions = options.Value;
            var ruleScore = DecisionRuleValidator.ComputeRuleScore(context, remittance, allocations, agentOptions);
            var decision = ParseDecision(llmResult.Decision);
            var ruleDecision = DecisionRuleValidator.ClassifyDecision(allocations, context, remittance, ruleScore, agentOptions);

            if (ruleScore < 70)
                decision = MatchDecisionType.ReviewRequired;
            else if (decision == MatchDecisionType.NoMatch && ruleDecision != MatchDecisionType.NoMatch)
                decision = ruleDecision;

            var finalConfidence = Math.Min(llmResult.Confidence, ruleScore);

            return new MatchResult
            {
                Decision = decision,
                Confidence = finalConfidence,
                Allocations = allocations,
                Rationale = llmResult.Rationale ?? "LLM match result.",
                LlmConfidence = llmResult.Confidence,
                RuleScore = ruleScore
            };
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "LLM decision failed; falling back to rule-based engine.");
            return await fallback.DecideAsync(context, cancellationToken);
        }
    }

    private static MatchDecisionType ParseDecision(string? value) => value?.ToUpperInvariant() switch
    {
        "SINGLE_INVOICE_MATCH" => MatchDecisionType.SingleInvoiceMatch,
        "MULTI_INVOICE_MATCH" => MatchDecisionType.MultiInvoiceMatch,
        "PARTIAL_MATCH" => MatchDecisionType.PartialMatch,
        "NO_MATCH" => MatchDecisionType.NoMatch,
        "REVIEW_REQUIRED" => MatchDecisionType.ReviewRequired,
        _ => MatchDecisionType.ReviewRequired
    };

    private sealed class LlmMatchResponse
    {
        public string? Decision { get; set; }
        public int Confidence { get; set; }
        public List<LlmAllocation> Allocations { get; set; } = [];
        public string? Rationale { get; set; }
    }

    private sealed class LlmAllocation
    {
        public string InvoiceNumber { get; set; } = "";
        public decimal Amount { get; set; }
    }
}
