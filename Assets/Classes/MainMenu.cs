using System.Collections;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Localization;
using System;
using UILabelElements;
using StringsLocalization;

public class MainMenu : MonoBehaviour
{
    public EscapeMenu escapeMenu;

    UIDocument document;

    void InitializeDocument()
    {
        document = GetComponent<UIDocument>();

        escapeMenu.InitializeAudio(document);

        VisualElement buttons = document.rootVisualElement.Q("buttons");

        Button newgameButton = buttons.Q("newgame") as Button;
        Button resumeButton = buttons.Q("resume") as Button;
        Button settingsButton = buttons.Q("settings") as Button;

        settingsButton.RegisterCallback<ClickEvent>(evt => {
            buttons.visible = false;
            escapeMenu.SetActiveMenu(EscapeMenu.Menus.Settings);
        });
    }

    void Awake()
    {
        InitializeDocument();
    }
}
