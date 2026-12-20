using UnityEngine;
using NumericsQuaternion = System.Numerics.Quaternion;
using NumericsVector = System.Numerics.Vector3;

namespace PowerFantasy.Runtime
{
    public static class SimulationVectors
    {
        public static NumericsVector ToNumerics(this Vector3 value) =>
            new NumericsVector(value.x, value.y, value.z);

        public static NumericsQuaternion ToNumerics(this Quaternion value) =>
            new NumericsQuaternion(value.x, value.y, value.z, value.w);

        public static Vector3 ToUnity(this NumericsVector value) =>
            new Vector3(value.X, value.Y, value.Z);

        public static Quaternion ToUnity(this NumericsQuaternion value) =>
            new Quaternion(value.X, value.Y, value.Z, value.W);
    }
}
