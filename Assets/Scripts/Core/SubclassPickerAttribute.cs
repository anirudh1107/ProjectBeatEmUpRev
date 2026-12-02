using UnityEngine;

namespace Core
{
    /// <summary>
    /// Put on a <c>[SerializeReference]</c> field (or list) to get a dropdown in the inspector that picks which
    /// concrete subclass of the field's type to create.
    /// </summary>
    public class SubclassPickerAttribute : PropertyAttribute
    {
    }
}
