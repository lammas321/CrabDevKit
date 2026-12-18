using System;
using System.Collections.Generic;
using UnhollowerBaseLib.Attributes;
using UnityEngine;
using UnityEngine.UI;

namespace CrabDevKit.Utilities;

/// <summary>Stands in for one of the game's textures, which CrabUi's bundle leaves out.</summary>
[InjectSerializedFields]
internal sealed class CrabGameTexture(IntPtr pointer) : MonoBehaviour(pointer)
{
    [InjectedSerializeField]
    private string _textureName;


    [HideFromIl2Cpp] public string TextureName => _textureName;
    [HideFromIl2Cpp] public bool IsSprite => GetComponent<RawImage>() == null;


    [HideFromIl2Cpp]
    public void Use(IReadOnlyDictionary<string, Texture2D> textures, IReadOnlyDictionary<string, Sprite> sprites)
    {
        if (IsSprite)
            GetComponent<Image>().sprite = sprites.GetValueOrDefault(_textureName);
        else
            GetComponent<RawImage>().texture = textures.GetValueOrDefault(_textureName);
    }
}