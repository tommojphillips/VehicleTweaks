using System.Reflection;
using HutongGames.PlayMaker;
using MSCLoader;
using UnityEngine;

namespace VehicleTweaks;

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
    
    public static bool find_var<T>(string parent, string gameobject, string playmaker, string var, out T t) where T : class, new() {
        GameObject g = GameObject.Find(parent);
        if (g == null) {
            ModConsole.Log($"[VehicleTweaks] Could not find parent GameObject: {parent}");
            t = null;
            return false;
        }
        return find_var(g.transform, gameobject, playmaker, var, out t);
    }
    public static bool find_var<T>(Transform parent, string gameobject, string playmaker, string var, out T t) where T : class, new() {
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
        return find_var(g.gameObject, playmaker, var, out t);
    }
    public static bool find_var<T>(GameObject parent, string gameobject, string playmaker, string var, out T t) where T : class, new() {
        if (parent == null) {
            ModConsole.Log($"[VehicleTweaks] Could not find var: {gameobject}.{playmaker}.{var}. parent was null.");
            t = null;
            return false;
        }
        return find_var(parent.transform, gameobject, playmaker, var, out t);
    }
    
    public static bool find_var<T>(string gameobject, string playmaker, string var, out T t) where T : class, new() {
        GameObject g = GameObject.Find(gameobject);
        if (g == null) {
            ModConsole.Log($"[VehicleTweaks] Could not find var: {gameobject}.{playmaker}.{var}. could not find gameobject.");
            t = null;
            return false;
        }
        return find_var(g, playmaker, var, out t);
    }
    public static bool find_var<T>(Transform transform, string playmaker, string var, out T t) where T : class, new() {
        if (transform == null) {
            ModConsole.Log($"[VehicleTweaks] Could not find var: {playmaker}.{var}. transform was null.");
            t = null;
            return false;
        }
        PlayMakerFSM fsm = transform.GetPlayMaker(playmaker);
        return find_var(fsm, var, out t);
    }
    public static bool find_var<T>(GameObject gameobject, string playmaker, string var, out T t) where T : class, new() {
        if (gameobject == null) {
            ModConsole.Log($"[VehicleTweaks] Could not find var: {playmaker}.{var}. gameobject was null.");
            t = null;
            return false;
        }
        return find_var(gameobject.transform, playmaker, var, out t);
    }
    
    public static bool find_var<T>(PlayMakerFSM playmaker, string var, out T t) where T : class, new() {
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

    /* Load extentions */

    public static void load(this FsmFloat fsm_float, string name) {
        if (fsm_float == null) {
            return;
        }
        if (SaveLoad.ValueExists(VehicleTweaksMod.mod, name)) {
            fsm_float.Value = SaveLoad.ReadValue<float>(VehicleTweaksMod.mod, name);
        }
    }
    public static void load(this FsmBool fsm_bool, string name) {
        if (fsm_bool == null) {
            return;
        }
        if (SaveLoad.ValueExists(VehicleTweaksMod.mod, name)) {
            fsm_bool.Value = SaveLoad.ReadValue<bool>(VehicleTweaksMod.mod, name);
        }
    }
    public static void load<T>(this T value, string name) where T : new() {
        if (SaveLoad.ValueExists(VehicleTweaksMod.mod, name)) {
            value = SaveLoad.ReadValue<T>(VehicleTweaksMod.mod, name);
        }
    }
    public static void load_or_default<T>(string name, out T value) where T : new() {
        value = SaveLoad.ReadValue<T>(VehicleTweaksMod.mod, name);
    }

    /* Save extentions */

    public static void save(this FsmFloat fsm_float, string name) {
        if (fsm_float == null) {
            return;
        }
        SaveLoad.WriteValue<float>(VehicleTweaksMod.mod, name, fsm_float.Value);
    }
    public static void save(this FsmBool fsm_bool, string name) {
        if (fsm_bool == null) {
            return;
        }
        SaveLoad.WriteValue<bool>(VehicleTweaksMod.mod, name, fsm_bool.Value);
    }
    public static void save<T>(this T value, string name) where T : new() {
        SaveLoad.WriteValue<T>(VehicleTweaksMod.mod, name, value);
    }
}
