using UnityEngine;

namespace Deepfall.World
{
    /// <summary>
    /// The one model each item has (0.6.16): what is worn or held, pictured, thrown and left lying on the ground. Made by
    /// the builder as "Model/Name", lying as it would on a floor: y up, and long things along x with the tip ahead.
    /// </summary>
    public static class ItemModel
    {
        public const string Prefix = "Model/";

        /// <summary>Turns a lying model to be held: tip ahead (+z), edge down.</summary>
        public static Quaternion Held => Quaternion.LookRotation(Vector3.up, Vector3.right);

        /// <summary>
        /// Shows an item's model in place of a plain shape, centred on it. The shape loses its scale, so its collider
        /// must be sized again. False, and nothing changes, if there is no such model.
        /// </summary>
        public static bool Put(GameObject shape, string key, Quaternion turn, out Vector3 size)
        {
            size = Vector3.zero;
            DressingCatalogue catalogue = DressingCatalogue.Active;
            GameObject prefab = catalogue != null ? catalogue.Find(key) : null;
            if (prefab == null || !prefab.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null)
            {
                return false;
            }

            Bounds bounds = filter.sharedMesh.bounds;
            shape.transform.localScale = Vector3.one;
            GameObject model = Object.Instantiate(prefab, shape.transform, false);
            model.name = "Model";
            model.transform.SetLocalPositionAndRotation(-(turn * bounds.center), turn);
            Vector3 turned = turn * bounds.size;
            size = new Vector3(Mathf.Abs(turned.x), Mathf.Abs(turned.y), Mathf.Abs(turned.z));
            if (shape.TryGetComponent(out Renderer plain))
            {
                plain.enabled = false;
            }

            return true;
        }
    }
}
