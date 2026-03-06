using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace vj0.ViewModels.ApiEndpoints;

public class GithubAPIEndpoint
{
    private static readonly HttpClient client = new HttpClient();

    static GithubAPIEndpoint()
    {
        client.DefaultRequestHeaders.Add("User-Agent", "vj0-Updater");
    }

    private const string APIUrl = "https://api.github.com/repos/Tectors/Core/commits/main";

    /// <summary>
    /// Fetches latest commit info from GitHub
    /// </summary>
    public static async Task<GithubAPIResponse> GetLatestCommitAsync()
    {
        string json = await client.GetStringAsync(APIUrl);
        return JsonSerializer.Deserialize<GithubAPIResponse>(json)!;
    }
}