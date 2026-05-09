using UnityEngine;

public class SocialLinkButtons : MonoBehaviour
{
    [Header("Social Links")]
    [SerializeField] private string facebookUrl = "https://www.facebook.com/profile.php?id=61589049295287";
    [SerializeField] private string discordUrl = "https://discord.gg/SUTsuFaeZA";

    public void OpenFacebook()
    {
        OpenUrl(facebookUrl);
    }

    public void OpenDiscord()
    {
        OpenUrl(discordUrl);
    }

    private void OpenUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            Debug.LogWarning("URL is empty.");
            return;
        }

        Application.OpenURL(url);
    }
}