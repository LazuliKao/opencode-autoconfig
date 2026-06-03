module OpenCodeAutoconfig.Core.ApiClient

open System
open System.IO
open System.Net.Http
open System.Text.Json.Nodes
open OpenCodeAutoconfig.Core.Types
open OpenCodeAutoconfig.Core.Config

/// Download models.dev API JSON with 24-hour cache
/// DI: sourceDirectory for cache path, httpClient for HTTP calls
let downloadModelsJson (sourceDirectory: string) (httpClient: HttpClient) =
    task {
        let url = "https://models.dev/api.json"
        let outputPath = Path.Combine(sourceDirectory, "models.json")

        // Check if file exists and is less than 1 day old
        if File.Exists outputPath then
            let fileAge = DateTime.Now - File.GetLastWriteTime outputPath

            if fileAge.TotalHours < 24.0 then
                printfn "models.json 最后更新于 %.1f 小时前，跳过下载 (将在 %.1f 小时后更新)" fileAge.TotalHours (24.0 - fileAge.TotalHours)
            else
                printfn "Downloading models.dev API JSON..."

                try
                    let! response = httpClient.GetAsync url
                    response.EnsureSuccessStatusCode() |> ignore

                    let! content = response.Content.ReadAsStringAsync()

                    // Parse and re-serialize with indentation
                    let jsonNode = JsonNode.Parse(content, nodeOptions)
                    let formattedJson = jsonNode.ToJsonString jsonOptions

                    File.WriteAllText(outputPath, formattedJson)
                    printfn "Saved models.json (%d bytes)" formattedJson.Length
                with ex ->
                    printfn "Warning: Failed to download models.json: %s" ex.Message
        else
            printfn "Downloading models.dev API JSON..."

            try
                let! response = httpClient.GetAsync url
                response.EnsureSuccessStatusCode() |> ignore

                let! content = response.Content.ReadAsStringAsync()

                // Parse and re-serialize with indentation
                let jsonNode = JsonNode.Parse(content, nodeOptions)
                let formattedJson = jsonNode.ToJsonString jsonOptions

                File.WriteAllText(outputPath, formattedJson)
                printfn "Saved models.json (%d bytes)" formattedJson.Length
            with ex ->
                printfn "Warning: Failed to download models.json: %s" ex.Message
    }

/// Fetch models from an endpoint's /models API
/// DI: httpClient parameter instead of inline creation
let fetchModels (httpClient: HttpClient) (baseUrl: string) (apiKey: string) =
    task {
        use request = new HttpRequestMessage(HttpMethod.Get, $"{baseUrl}/models")
        request.Headers.Authorization <- System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey)

        let! response = httpClient.SendAsync request
        response.EnsureSuccessStatusCode() |> ignore

        let! content = response.Content.ReadAsStringAsync()
        return content
    }
