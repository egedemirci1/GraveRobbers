using UnityEngine;

namespace GraveRobbers.MainMenu
{
    public sealed partial class MainMenuScreen
    {
        static void ApplyDisplay()
        {
            if (PlayerPrefs.HasKey("Fullscreen"))
                Screen.fullScreen = PlayerPrefs.GetInt("Fullscreen")!=0;
            if (PlayerPrefs.HasKey("VSync"))
                QualitySettings.vSyncCount = PlayerPrefs.GetInt("VSync");
        }

        void ShowSettings()
        {
            ResetPage();
            Label("NAME  /  "+CrewProfile.Name,.83f,1,()=>ProfilePage(false),.045f,.96f);
            Adjust("VOLUME","MasterVolume",.05f,0,1,.66f);
            Adjust("MOUSE","LookScale",.05f,.25f,2.5f,.49f);
            Toggle("FULLSCREEN","Fullscreen",Screen.fullScreen,.32f);
            Toggle("V-SYNC","VSync",QualitySettings.vSyncCount>0,.15f);
            Label("BACK",0,.15f,ShowMain);
        }

        void Adjust(string title,string key,float step,float min,float max,float y)
        {
            float value = Mathf.Clamp(PlayerPrefs.GetFloat(key,1),min,max);
            FieldLabel(title,y,y+.16f);
            var label = TextAt("",page.transform,.48f,y,.76f,y+.16f,24);
            void Change(float delta)
            {
                value = Mathf.Clamp(value+delta,min,max);
                label.text = Mathf.RoundToInt(value*100)+"%";
                if (delta==0) return;
                if (key=="MasterVolume") AudioListener.volume = value;
                PlayerPrefs.SetFloat(key,value);
                PlayerPrefs.Save();
            }
            Change(0);
            Label("-",y,y+.16f,()=>Change(-step),.36f,.48f);
            Label("+",y,y+.16f,()=>Change(step),.77f,.92f);
        }

        void Toggle(string title,string key,bool initial,float y)
        {
            bool value = PlayerPrefs.GetInt(key,initial ? 1 : 0)!=0;
            var state = TextAt(value ? "ON" : "OFF",page.transform,.68f,y,.92f,y+.16f,24);
            Label(title,y,y+.16f,()=>
            {
                value = !value;
                state.text = value ? "ON" : "OFF";
                PlayerPrefs.SetInt(key,value ? 1 : 0);
                PlayerPrefs.Save();
                ApplyDisplay();
            },.045f,.95f);
        }
    }
}
