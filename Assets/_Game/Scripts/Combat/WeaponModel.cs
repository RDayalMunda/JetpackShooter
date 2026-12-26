using UnityEngine;

namespace JetpackShooter
{
    /// <summary>Puts a weapon's model into the scene. The models have different origins, so all are centred.</summary>
    public static class WeaponModel
    {
        /// <summary>Creates the model pointing forwards. The size is measured before the parent's scale.</summary>
        public static GameObject Create(WeaponDefinition weapon, Transform parent, out Vector3 size)
        {
            GameObject model = Object.Instantiate(weapon.model, parent);
            Bounds bounds = Measure(model.transform);
            size = bounds.size;
            // The Kenney models point backwards, so they are turned around.
            Quaternion turn = Quaternion.Euler(0f, 180f, 0f);
            model.transform.SetLocalPositionAndRotation(-(turn * bounds.center), turn);
            return model;
        }

        static Bounds Measure(Transform model)
        {
            var bounds = new Bounds();
            bool first = true;
            foreach (MeshFilter part in model.GetComponentsInChildren<MeshFilter>())
            {
                Matrix4x4 toModel = model.worldToLocalMatrix * part.transform.localToWorldMatrix;
                Bounds mesh = part.sharedMesh.bounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    var side = new Vector3((corner & 1) * 2 - 1, (corner & 2) - 1, (corner & 4) / 2 - 1);
                    Vector3 point = toModel.MultiplyPoint3x4(mesh.center + Vector3.Scale(mesh.extents, side));
                    if (first) bounds = new Bounds(point, Vector3.zero);
                    else bounds.Encapsulate(point);
                    first = false;
                }
            }
            bounds = new Bounds(Vector3.Scale(bounds.center, model.localScale), Vector3.Scale(bounds.size, model.localScale));
            return bounds;
        }
    }
}
