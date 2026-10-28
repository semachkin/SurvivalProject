using System.Collections;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Localization;
using System;
using UILabelElements;
using StringsLocalization;

public class MainMenu : UIMenuParent
{
    void InitializeDocument()
    {
        VisualElement buttons = document.rootVisualElement.Q("buttons");

        Button newgameButton = buttons.Q("newgame") as Button;
        Button resumeButton = buttons.Q("resume") as Button;
        Button settingsButton = buttons.Q("settings") as Button;

        EscapeMenu escapeMenu = EscapeMenu.Instance;

        escapeMenu.MenuCloseEvent += (menu, initiator) => {
            if (menu == EscapeMenu.Menus.Settings && (initiator as MainMenu) == this)
            {
                buttons.visible = true;
            }
        };

        settingsButton.RegisterCallback<ClickEvent>(evt => {
            buttons.visible = false;

            escapeMenu.SetActiveMenu(EscapeMenu.Menus.Settings, this);
        });

        newgameButton.RegisterCallback<ClickEvent>(evt => {
            buttons.visible = false;

            CharacterEditor.Instance.CreateEditSession(serialized => {
                print(serialized);
            });
        });
    }

    protected override void Awake()
    {
        base.Awake();

        InitializeDocument();
    }
}
