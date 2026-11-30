using UnityEngine;
using UnityEngine.UI;

// Slider de volumen general (AudioListener). Se guarda entre sesiones.
public class MasterVolumeSlider : MonoBehaviour
{
    private const string Key = "master_volume";
    [SerializeField] private Slider slider;

    private void Awake()
    {
        AudioListener.volume = PlayerPrefs.GetFloat(Key, 1f);
        slider.onValueChanged.AddListener(OnChanged);
    }

    private void OnEnable() { slider.SetValueWithoutNotify(AudioListener.volume); }

    private void OnChanged(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat(Key, value);
    }
}