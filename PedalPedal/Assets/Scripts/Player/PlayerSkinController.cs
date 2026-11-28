using System.Collections.Generic;
using UnityEngine;

public class PlayerSkinController : MonoBehaviour
{
    public List<PlayerSkin> playerSkins = new List<PlayerSkin>();

    [Header("Renderers")]
    [SerializeField] SpriteRenderer LeftCharRenderer1;
    [SerializeField] SpriteRenderer LeftCharRenderer2;
    [SerializeField] SpriteRenderer RightCharRenderer1;
    [SerializeField] SpriteRenderer RightCharRenderer2;

    public void ChangeSkin(int skinID, int genderType) // 0 both | 1 boy | 2 girl
    {
        Sprite leftCharSprite = null;
        Sprite rightCharSprite = null;
        foreach (PlayerSkin skin in playerSkins)
        {
            if (skin.ID == skinID)
            {
                if (genderType == 0) // both
                {
                    leftCharSprite = skin.boySkin[(int) skin.boyGirlIndex.x];
                    rightCharSprite = skin.GirlSkin[(int) skin.boyGirlIndex.y];
                } else if (genderType == 1) // boy
                {
                    leftCharSprite = skin.boySkin[0];
                    rightCharSprite = skin.boySkin[1];
                } else // girl
                {
                    leftCharSprite = skin.GirlSkin[0];
                    rightCharSprite = skin.GirlSkin[1];
                }
                LeftCharRenderer2.sprite = leftCharSprite;
                LeftCharRenderer1.sprite = leftCharSprite;
                RightCharRenderer1.sprite = rightCharSprite;
                RightCharRenderer2.sprite = rightCharSprite;
                break;
            }
        }
    }
}
