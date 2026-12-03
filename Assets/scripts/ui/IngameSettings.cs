using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static BossAttacksManager;

public class IngameSettings : MonoBehaviour
{
    public GameObject panel;
    public GameObject[] musicIcons;
    public GameObject[] soundIcons;
    public TMPro.TMP_Text field;
    public TMPro.TMP_Text soundsField;
    public TMPro.TMP_Text fieldExit;
    public TMPro.TMP_Text fieldBuy;
    [Header("TV retro (opcional: conectar en el editor)")]
    public TMPro.TMP_Text crtField;
    public GameObject[] crtIcons; // [0] = encendido, [1] = apagado (igual que musicIcons)
    bool audioOn = true;
    bool soundsOn = true;

    void Start()
    {
        panel.SetActive(false); 
        fieldExit.text = "MAIN MENU";
    }    
    public void Open()
    {
        audioOn = !MusicManager.Instance.mute;
        soundsOn = !MusicManager.Instance.soundManager.mute;
        Time.timeScale = 0;
        panel.SetActive(true);
        SetAudio();
        SetSounds();
        SetCRT();
        Events.OnGamePaused(true);
    }
    // Se aplica en el momento: con la pausa abierta ya se ve el cambio detrás del panel.
    public void ToggleCRT()
    {
        Data.Instance.ToggleCRT();
        SetCRT();
    }
    void SetCRT()
    {
        bool on = Data.Instance.useCRT;
        if (crtIcons != null && crtIcons.Length >= 2)
        {
            crtIcons[0].SetActive(on);
            crtIcons[1].SetActive(!on);
        }
        if (crtField != null)
            crtField.text = on ? "RETRO TV ON" : "RETRO TV OFF";
    }
    public void Exit()
    {
        Game.Instance.GotoLevelSelector();
    }
    public void ToggleAudio()
    {
        audioOn = !audioOn;
        SetAudio();
    }
    public void Buy()
    {
        Events.IAPInit();
    }
    void SetAudio()
    {
        if (audioOn)
        {
            musicIcons[0].SetActive(true);
            musicIcons[1].SetActive(false);
            field.text = "MUSIC ON";
        }
        else
        {
            musicIcons[1].SetActive(true);
            musicIcons[0].SetActive(false);
            field.text = "MUSIC OFF";
        }
    }
    public void ToggleSounds()
    {
        soundsOn = !soundsOn;
        SetSounds();
    }
    void SetSounds()
    {
        if (soundsOn)
        {
            soundIcons[0].SetActive(true);
            soundIcons[1].SetActive(false);
            soundsField.text = "SOUNDS ON";
        }
        else
        {
            soundIcons[1].SetActive(true);
            soundIcons[0].SetActive(false);
            soundsField.text = "SOUNDS OFF";
        }
    }
    public void Close()
    {
        Events.MuteMusic(!audioOn);
        Events.MuteSounds(!soundsOn);

        Events.RalentaTo(1, 0.15f);
        panel.SetActive(false);
        Events.OnGamePaused(false);
    }
}
