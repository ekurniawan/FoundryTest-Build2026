// Equivalent of: pip install azure-ai-projects>=2.1.0
// pip install azure-identity
// C# uses DefaultAzureCredential + direct HTTP to the project endpoint

using Azure.Core;
using Azure.Identity;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

// Equivalent to: endpoint = "https://actopenclawfoundry.services.ai.azure.com/api/projects/proj-default"
const string projectEndpoint = "https://actopenclawfoundry.services.ai.azure.com/api/projects/proj-default";

// Equivalent to: my_agent = "expenses-agent" / my_version = "2"
const string agentName = "expenses-agent";
const string agentVersion = "2";

// Equivalent to: project_client = AIProjectClient(endpoint=endpoint, credential=DefaultAzureCredential())
DefaultAzureCredential credential = new();
AccessToken token = credential.GetToken(new TokenRequestContext(["https://ai.azure.com/.default"]));

// Equivalent to: openai_client = project_client.get_openai_client()
// get_openai_client() routes through {projectEndpoint}/openai/v1
using HttpClient http = new();
http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);

string responsesUrl = $"{projectEndpoint}/openai/v1/responses";


var payload = new
{
    input = new[]
    {
        new { role = "user", content = "Tell me what you can help with." },
    },
    agent_reference = new
    {
        name = agentName,
        version = agentVersion,
        type = "agent_reference",
    },
};

string json = JsonSerializer.Serialize(payload);
using StringContent content = new(json, Encoding.UTF8, "application/json");
using HttpResponseMessage httpResponse = await http.PostAsync(responsesUrl, content);

string responseBody = await httpResponse.Content.ReadAsStringAsync();

if (!httpResponse.IsSuccessStatusCode)
{
    Console.WriteLine($"Request failed: {(int)httpResponse.StatusCode} {httpResponse.ReasonPhrase}");
    Console.WriteLine(responseBody);
    return;
}

// Equivalent to: print(f"Response output: {response.output_text}")
using JsonDocument doc = JsonDocument.Parse(responseBody);

string? outputText = null;

if (doc.RootElement.TryGetProperty("output_text", out JsonElement topLevelText))
{
    outputText = topLevelText.GetString();
}
else if (doc.RootElement.TryGetProperty("output", out JsonElement outputItems)
    && outputItems.ValueKind == JsonValueKind.Array)
{
    foreach (JsonElement item in outputItems.EnumerateArray())
    {
        if (!item.TryGetProperty("content", out JsonElement contentItems)
            || contentItems.ValueKind != JsonValueKind.Array) continue;

        foreach (JsonElement contentItem in contentItems.EnumerateArray())
        {
            if (contentItem.TryGetProperty("type", out JsonElement type)
                && type.GetString() == "output_text"
                && contentItem.TryGetProperty("text", out JsonElement nestedText))
            {
                outputText = nestedText.GetString();
                break;
            }
        }
        if (outputText is not null) break;
    }
}

if (outputText is not null)
{
    Console.WriteLine($"Response output: {outputText}");
}
else
{
    Console.WriteLine("output_text not found. Full response:");
    Console.WriteLine(responseBody);
}



/*using Azure.Identity;
using OpenAI;
using OpenAI.Responses;
using System.ClientModel.Primitives;

#pragma warning disable OPENAI001

const string deploymentName = "gpt-5.4-mini";
const string endpoint = "https://actopenclawfoundry.services.ai.azure.com/openai/v1";

BearerTokenPolicy tokenPolicy = new(
    new DefaultAzureCredential(),
    "https://ai.azure.com/.default");

ResponsesClient client = new(
    tokenPolicy,
    new ResponsesClientOptions()
    {
        Endpoint = new Uri($"{endpoint}"),
    });
CreateResponseOptions options = new()
{
    Model = deploymentName,
    InputItems =
    {
        ResponseItem.CreateUserMessageItem("Ibukota Indonesia?"),
    },
};

ResponseResult response = client.CreateResponse(options);

Console.WriteLine($"[ASSISTANT]: {response.GetOutputText()}");
*/