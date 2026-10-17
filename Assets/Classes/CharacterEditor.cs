using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Localization;
using System;
using UILabelElements;
using StringsLocalization;

public class CharacterEditor : UIMenuParent
{
    public static CharacterEditor Instance;

    public Character.CharacterSerialized defaultCharacter;

    public void InitializeDocument()
    {
        VisualElement slidersFrame = document.rootVisualElement.Q("sliders");
    }

    public void StartSession(Character character)
    {
        character.characterComponents.rigidBody.Sleep();

        Visible = true;

        
    }

    public void CreateEditSession(Character.CharacterSerialized serialized = null)
    {
        serialized ??= defaultCharacter;

        Character characer = Character.CreateCharacter(serialized);

        StartSession(characer);
    }

    protected override void Awake()
    {
        base.Awake();

        CharacterEditor.Instance = this;

        InitializeDocument();

        Visible = false;
    }
}
