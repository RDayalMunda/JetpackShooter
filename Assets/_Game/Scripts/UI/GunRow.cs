using UnityEngine;
using UnityEngine.UI;

namespace JetpackShooter
{
    /// <summary>One of the two guns in the corner of the screen: its picture, name and bullets.</summary>
    public class GunRow : MonoBehaviour
    {
        [SerializeField] Image background, icon;
        [SerializeField] Text nameText, ammoText;
        [SerializeField] Color inHandColor = new Color(0.1f, 0.45f, 0.75f, 0.6f);
        [SerializeField] Color otherColor = new Color(0f, 0f, 0f, 0.25f);
        [Tooltip("How visible the gun that is not in hand is.")]
        [SerializeField, Range(0f, 1f)] float otherAlpha = 0.55f;

        WeaponDefinition shownWeapon;
        int shownLoaded = -1, shownSpare = -1;
        bool shownReloading;

        public void Show(in Gun gun, bool inHand, bool reloading, Color ammoColor)
        {
            Color plain = inHand ? Color.white : new Color(1f, 1f, 1f, otherAlpha);
            background.color = inHand ? inHandColor : otherColor;
            icon.color = nameText.color = plain;
            ammoText.color = inHand ? ammoColor : plain;

            if (shownWeapon != gun.Definition)
            {
                shownWeapon = gun.Definition;
                icon.sprite = shownWeapon.icon;
                nameText.text = shownWeapon.displayName;
            }
            // Text is rebuilt only when it changes, because rebuilding it is slow on phones.
            if (shownLoaded == gun.Loaded && shownSpare == gun.Spare && shownReloading == reloading) return;
            shownLoaded = gun.Loaded;
            shownSpare = gun.Spare;
            shownReloading = reloading;
            ammoText.text = reloading ? "Reloading" : gun.IsEmpty ? "Empty" : $"{gun.Loaded} / {gun.Spare}";
        }
    }
}
