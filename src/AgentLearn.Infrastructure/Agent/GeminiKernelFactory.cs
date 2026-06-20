using AgentLearn.Infrastructure.Options;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Connectors.Google;

namespace AgentLearn.Infrastructure.Agent;

public sealed class GeminiKernelFactory(IOptions<GeminiOptions> options)
{
    public Kernel Create(ArAgentToolsPlugin plugin)
    {
        var gemini = options.Value;
        var builder = Kernel.CreateBuilder();
        builder.AddGoogleAIGeminiChatCompletion(gemini.ModelId, gemini.ApiKey!);
        var kernel = builder.Build();
        plugin.Register(kernel);
        return kernel;
    }
}
