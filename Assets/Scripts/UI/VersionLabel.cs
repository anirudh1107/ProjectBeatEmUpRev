using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Shows the build version on a text, e.g. "Demo v0.1.0". The number comes from
    /// Project Settings > Player > Version, so it only has to be changed in one place.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class VersionLabel : MonoBehaviour
    {
        [SerializeField] private string prefix = "Demo v";

        private void Awake()
        {
            GetComponent<TMP_Text>().text = prefix + Application.version;
        }
    }
}
