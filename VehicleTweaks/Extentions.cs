using System.Reflection;
using HutongGames.PlayMaker;
using MSCLoader;
using UnityEngine;

namespace VehicleTweaks;

public static class Door {

    public static void openDoor(Transform door, float min, float max) {
        FixedJoint door_lock = door.GetComponent<FixedJoint>();
        if (door_lock != null) {
            Transform.DestroyImmediate(door_lock);
        }
        HingeJoint door_hinge = door.GetComponent<HingeJoint>();
        if (door_hinge != null) {
            door_hinge.limits = new JointLimits() { 
                max = max,
                min = min
            };
        }
    }
}
public static class SaveLoad {
    /* Load extentions */
    
    public static T load<T>(string name) where T : new() {
        return MSCLoader.SaveLoad.ReadValue<T>(VehicleTweaksMod.mod, name);
    }
    public static float load(string name, float min, float max) {
        if (MSCLoader.SaveLoad.ValueExists(VehicleTweaksMod.mod, name)) {
            float f = MSCLoader.SaveLoad.ReadValue<float>(VehicleTweaksMod.mod, name);
            if (f < min) {
                return min;
            }
            else if (f > max) {
                return max;
            }
            else {
                return f;
            }
        }
        return 0;
    }

    /* Save extentions */

    public static void save(this FsmFloat fsm_float, string name) {
        if (fsm_float == null) {
            return;
        }
        MSCLoader.SaveLoad.WriteValue<float>(VehicleTweaksMod.mod, name, fsm_float.Value);
    }
    public static void save(this FsmBool fsm_bool, string name) {
        if (fsm_bool == null) {
            return;
        }
        MSCLoader.SaveLoad.WriteValue<bool>(VehicleTweaksMod.mod, name, fsm_bool.Value);
    }
    public static void save<T>(this T value, string name) where T : new() {
        MSCLoader.SaveLoad.WriteValue<T>(VehicleTweaksMod.mod, name, value);
    }
}
public static class Extentions {
    private readonly static MethodInfo forceFsmState = typeof(Fsm).GetMethod("SwitchState", BindingFlags.Instance | BindingFlags.NonPublic);
    private readonly static FieldInfo engineAngularVelo = typeof(Drivetrain).GetField("engineAngularVelo", BindingFlags.Instance | BindingFlags.NonPublic);
    private readonly static FieldInfo idleNetTorque = typeof(Drivetrain).GetField("idleNetTorque", BindingFlags.Instance | BindingFlags.NonPublic);
    private readonly static FieldInfo netTorque = typeof(Drivetrain).GetField("netTorque", BindingFlags.Instance | BindingFlags.NonPublic);
    private readonly static FieldInfo netTorqueImpulse = typeof(Drivetrain).GetField("netTorqueImpulse", BindingFlags.Instance | BindingFlags.NonPublic);
    private readonly static FieldInfo wheelImpulse = typeof(Drivetrain).GetField("wheelImpulse", BindingFlags.Instance | BindingFlags.NonPublic);
    private readonly static FieldInfo clutchSpeed = typeof(Drivetrain).GetField("clutchSpeed", BindingFlags.Instance | BindingFlags.NonPublic);

    /* PlayMakerFSM extentions */

    public static void switchState(this PlayMakerFSM playmaker, FsmState state) {
        forceFsmState.Invoke(playmaker.Fsm, new object[] { state });
    }
    public static void switchState(this PlayMakerFSM playmaker, string state) {
        forceFsmState.Invoke(playmaker.Fsm, new object[] { playmaker.GetState(state) });
    }

    /* Drivetrain extentions */

    public static void setRpm(this Drivetrain drivetrain, float rpm) {
        engineAngularVelo.SetValue(drivetrain, rpm * drivetrain.RPM2angularVelo);
    }
    public static void setIdleNetTorque(this Drivetrain drivetrain, float torque) {
        idleNetTorque.SetValue(drivetrain, torque);
    }
    public static float getIdleNetTorque(this Drivetrain drivetrain) {
        return (float)idleNetTorque.GetValue(drivetrain);
    }
    public static float getNetTorque(this Drivetrain drivetrain) {
        return (float)netTorque.GetValue(drivetrain);
    }
    public static float getNetTorqueImpulse(this Drivetrain drivetrain) {
        return (float)netTorqueImpulse.GetValue(drivetrain);
    }
    public static float getWheelImpluse(this Drivetrain drivetrain) {
        return (float)wheelImpulse.GetValue(drivetrain);
    }
    public static float getClutchSpeed(this Drivetrain drivetrain) {
        return (float)clutchSpeed.GetValue(drivetrain);
    }

    /* Load Var */
    
    public static bool findVar<T>(string parent, string gameobject, string playmaker, string var, out T t) where T : class, new() {
        GameObject g = GameObject.Find(parent);
        if (g == null) {
            ModConsole.Log($"[VehicleTweaks] Could not find parent GameObject: {parent}");
            t = null;
            return false;
        }
        return findVar(g.transform, gameobject, playmaker, var, out t);
    }
    public static bool findVar<T>(Transform parent, string gameobject, string playmaker, string var, out T t) where T : class, new() {
        if (parent == null) {
            ModConsole.Log($"[VehicleTweaks] Could not find var: {gameobject}.{playmaker}.{var}. parent was null.");
            t = null;
            return false;
        }
        Transform g = parent.Find(gameobject);
        if (g == null) {
            ModConsole.Log($"[VehicleTweaks] Could not find var: {gameobject}.{playmaker}.{var}. could not find gameobject.");
            t = null;
            return false;
        }
        return findVar(g.gameObject, playmaker, var, out t);
    }
    public static bool findVar<T>(GameObject parent, string gameobject, string playmaker, string var, out T t) where T : class, new() {
        if (parent == null) {
            ModConsole.Log($"[VehicleTweaks] Could not find var: {gameobject}.{playmaker}.{var}. parent was null.");
            t = null;
            return false;
        }
        return findVar(parent.transform, gameobject, playmaker, var, out t);
    }
    
    public static bool findVar<T>(string gameobject, string playmaker, string var, out T t) where T : class, new() {
        GameObject g = GameObject.Find(gameobject);
        if (g == null) {
            ModConsole.Log($"[VehicleTweaks] Could not find var: {gameobject}.{playmaker}.{var}. could not find gameobject.");
            t = null;
            return false;
        }
        return findVar(g, playmaker, var, out t);
    }
    public static bool findVar<T>(Transform transform, string playmaker, string var, out T t) where T : class, new() {
        if (transform == null) {
            ModConsole.Log($"[VehicleTweaks] Could not find var: {playmaker}.{var}. transform was null.");
            t = null;
            return false;
        }
        PlayMakerFSM fsm = transform.GetPlayMaker(playmaker);
        return findVar(fsm, var, out t);
    }
    public static bool findVar<T>(GameObject gameobject, string playmaker, string var, out T t) where T : class, new() {
        if (gameobject == null) {
            ModConsole.Log($"[VehicleTweaks] Could not find var: {playmaker}.{var}. gameobject was null.");
            t = null;
            return false;
        }
        return findVar(gameobject.transform, playmaker, var, out t);
    }
    
    public static bool findVar<T>(this PlayMakerFSM playmaker, string var, out T t) where T : class, new() {
        if (playmaker == null) {
            ModConsole.Log($"[VehicleTweaks] Could not find var: {var}. playmaker was null.");
            t = null;
            return false;
        }
        t = playmaker.GetVariable<T>(var);
        if (t == null) {
            ModConsole.Log($"[VehicleTweaks] Could not find var: {playmaker.name}.{var}. variable doesn't exist.");
            return false;
        }
        return true;
    }
}
