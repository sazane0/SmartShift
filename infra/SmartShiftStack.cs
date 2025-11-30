using Amazon.CDK;
using Amazon.CDK.AWS.Lambda;
using Constructs;

namespace SmartShift.Infra
{
    public class SmartShiftStack : Stack
    {
        internal SmartShiftStack(Construct scope, string id, IStackProps props = null) : base(scope, id, props)
        {
            // Lambda Function
            var backendFunction = new Function(this, "BackendFunction", new FunctionProps
            {
                Runtime = Runtime.DOTNET_8,
                Code = Code.FromAsset("src/SmartShift.Backend/bin/Release/net8.0/publish"),
                Handler = "SmartShift.Backend",
                Architecture = Architecture.ARM_64,
                MemorySize = 512,
                Timeout = Duration.Seconds(30)
            });

            // Function URL (Simpler than API Gateway for MVP)
            var fnUrl = backendFunction.AddFunctionUrl(new FunctionUrlOptions
            {
                AuthType = FunctionUrlAuthType.NONE,
                Cors = new FunctionUrlCorsOptions
                {
                    AllowedOrigins = new[] { "*" },
                    AllowedMethods = new[] { Amazon.CDK.AWS.Lambda.HttpMethod.ALL },
                    AllowedHeaders = new[] { "*" }
                }
            });

            new CfnOutput(this, "ApiUrl", new CfnOutputProps { Value = fnUrl.Url });
        }
    }
}
