using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class OptionsMenu : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is create

    bool isMuted;
    public TextMeshProUGUI volumeText;
    float volume;
    

    public void VolumeSlider(float desiredVolume)
    {
        volume = desiredVolume;

        if (isMuted) return;
        AudioListener.volume = desiredVolume;
        volumeText.text = $"Volume: {(desiredVolume * 100).ToString("F0")}%";
    }

    public void MuteVolume(bool mute)
    {
        AudioListener.volume = mute ? 0 : volume;

        isMuted = mute;
    }

}
