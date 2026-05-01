namespace AIBabaG.Web.Services;

public class GoogleAuthOptions
{
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public bool EnableGoogleAuth { get; set; }
}

public class DevModeOptions
{
    public bool EnableGuestLogin { get; set; } = true;
}

public class ApiOptions
{
    public HuggingFaceOptions HuggingFace { get; set; } = new();
    public IpLocationOptions IpLocation { get; set; } = new();
    public YoloOptions Yolo { get; set; } = new();
}

public class HuggingFaceOptions
{
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "microsoft/DialoGPT-medium";
}

public class IpLocationOptions
{
    public string BaseUrl { get; set; } = "https://ipapi.co";
}

public class YoloOptions
{
    public string Endpoint { get; set; } = "https://api-inference.huggingface.co/models/hustvl/yolos-tiny";
}
