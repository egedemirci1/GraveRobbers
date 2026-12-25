using UnityEngine;
using UnityEngine.InputSystem;

namespace GraveRobbers.MainMenu
{
    internal static class CrewProfile
    {
        const string Key = "Crew.DisplayName";
        internal const int Limit = 16;
        internal static string Name => Valid(PlayerPrefs.GetString(Key,""));

        internal static string Valid(string raw)
        {
            string name = (raw ?? "").Trim();
            if (name.Length>Limit) return "";
            bool hasLetterOrDigit = false;
            foreach (char ch in name)
            {
                if (char.IsLetterOrDigit(ch)) hasLetterOrDigit = true;
                else if (ch!=' ' && ch!='-' && ch!='_' && ch!='.') return "";
            }
            return hasLetterOrDigit ? name : "";
        }

        internal static void Save(string value)
        {
            PlayerPrefs.SetString(Key,value);
            PlayerPrefs.Save();
        }
    }

    public sealed partial class MainMenuScreen
    {
        bool profileOpen, firstProfile;

        void ProfilePage(bool first)
        {
            ResetPage();
            profileOpen = true;
            firstProfile = first;
            TextAt("CREW IDENTIFICATION",page.transform,0,.76f,1,.98f,30);
            FieldLabel("NAME",.49f,.69f);
            var field = Input(CrewProfile.Name,.49f,.69f);
            field.characterLimit = CrewProfile.Limit;
            field.textComponent.supportRichText = false;
            field.Select();
            field.ActivateInputField();
            var help = TextAt("1 - 16 CHARACTERS",page.transform,0,.27f,1,.45f,21);
            void Save()
            {
                if (!profileOpen) return;
                string name = CrewProfile.Valid(field.text);
                if (name.Length==0)
                {
                    help.text = "ENTER A NAME   /   LETTERS, NUMBERS, SPACE, . - _";
                    field.Select();
                    field.ActivateInputField();
                    return;
                }
                CrewProfile.Save(name);
                if (first) ShowMain(); else ShowSettings();
            }
            field.onEndEdit.AddListener(_ =>
            {
                var keys = Keyboard.current;
                if (keys!=null && (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame))
                    Save();
            });
            Label(first ? "CONTINUE" : "SAVE",.03f,.23f,Save,.1f,.58f);
            if (!first) Label("CANCEL",.03f,.23f,ShowSettings,.6f,.95f);
        }
    }
}
