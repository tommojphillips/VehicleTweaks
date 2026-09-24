using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HutongGames.PlayMaker;
using MSCLoader;
using UnityEngine;

namespace VehicleTweaks;

public class PushVehicle : MonoBehaviour {
    enum Mode {
        Directional,
        Linear,
    }

    public Collider set_pushing_collider;
    public Collider set_driving_collider;
    public string vehicle_name;
    public FsmBool player_in_car;
    public Transform driving_pivot;
    public PlayMakerFSM drive_trigger_fsm;
    public string drive_trigger_state;
    public PlayMakerFSM player_trigger_fsm;
    public string player_trigger_state;
    public static float force;
    public static float max_speed_factor;

    FsmBool gui_use;
    FsmString gui_text;
    bool interaction;
    bool interaction1;
    bool pushing_vehicle;
    GameObject player;
    AxisCarController controller;
    CharacterController character_controller;
    CharacterMotor character_motor;
    FPSInputController character_input;
    Rigidbody rb;
    FsmFloat max_speed;
    FsmString player_current_vehicle;
    FsmBool player_stop;
    Drivetrain drivetrain;
    Axles axles;

    float input;
    float input1;
    float input2;
    Vector3 force_vector;
    Mode mode;

    public void Start() {
        gui_use = PlayMakerGlobals.Instance.Variables.FindFsmBool("GUIuse");
        gui_text = PlayMakerGlobals.Instance.Variables.FindFsmString("GUIinteraction");
        player_current_vehicle = PlayMakerGlobals.Instance.Variables.FindFsmString("PlayerCurrentVehicle");
        player_stop = PlayMakerGlobals.Instance.Variables.FindFsmBool("PlayerStop");
        max_speed = PlayMakerGlobals.Instance.Variables.FindFsmFloat("PlayerMovementSpeed");
        
        controller = GetComponentInParent<AxisCarController>();
        drivetrain = GetComponentInParent<Drivetrain>();
        axles = GetComponentInParent<Axles>();
        rb = GetComponentInParent<Rigidbody>();

        player = GameObject.Find("PLAYER");
        character_controller = player.GetComponent<CharacterController>();
        character_motor = player.GetComponent<CharacterMotor>();
        character_input = player.GetComponent<FPSInputController>();
        
        mode = Mode.Linear;
    }

    public void Update() {
        if (!player_in_car.Value && UnifiedRaycast.GetHitInteraction(set_pushing_collider)) {
            interaction = true;
            gui_use.Value = true;
            if (pushing_vehicle) {
                gui_text.Value = "Stop Pushing Vehicle";
            }
            else {
                gui_text.Value = "Start Pushing Vehicle";
            }
            if (Input.GetMouseButtonDown(0)) {
                if (pushing_vehicle) {
                    exit_pushing_mode();
                }
                else {
                    enter_pushing_mode();
                }
            }
        }
        else if (interaction) {
            interaction = false;
            gui_use.Value = false;
            gui_text.Value = "";
        }

        if (pushing_vehicle) {
            if (cInput.GetButtonDown("DrivingMode")) {
                exit_pushing_mode();
                return;
            }

            if (UnifiedRaycast.GetHitInteraction(set_driving_collider)) {
                interaction1 = true;
                gui_use.Value = true;
                gui_text.Value = "Jump in Drivers seat";

                if (Input.GetMouseButtonDown(0)) {
                    exit_pushing_mode();
                    enter_driving_mode();
                    return;
                }
            }
            else if (interaction1) {
                interaction1 = false;
                gui_use.Value = false;
                gui_text.Value = "";
            }

            //input = cInput.GetAxis("PlayerVertical");
            input1 = cInput.GetAxis("Throttle");
            if (input1 == 0f) {
                input1 = cInput.GetButton("ThrottleOn") ? 1f : 0f;
            }

            input2 = -cInput.GetAxis("Brake");
            if (input2 == 0f) {
                input2 = cInput.GetButton("BrakeOn") ? -1f : 0f;
            }

            float forward_speed = Vector3.Dot(rb.velocity, rb.transform.forward);
            float t = Mathf.InverseLerp(max_speed.Value * max_speed_factor, 0f, Mathf.Abs(forward_speed));
            switch (mode) {
                case Mode.Directional:
                    float dot = Vector3.Dot(player.transform.forward, transform.forward);
                    input = input1 * Mathf.Sign(dot);
                    controller.brakeAxis = "Brake";
                    break;

                default:
                case Mode.Linear:
                    if (forward_speed > 0.5f) {
                        input = (input1);
                        controller.brakeAxis = "Brake";
                    }
                    else if (forward_speed < -0.5f) {
                        input = (input2);
                        controller.brakeAxis = "Throttle";
                    }
                    else {
                        input = (input1 + input2);
                        controller.brakeAxis = "None";
                    }
                    break;
            }
            
            force_vector = transform.forward * force * t * input;
        }
    }
    public void FixedUpdate() {
        if (pushing_vehicle) {
            rb.AddForce(force_vector);
        }
    }

    private void enter_driving_mode() {
        player.transform.SetParent(driving_pivot, true);
        player.transform.localPosition = new Vector3(-0.022f, -0.66f, 0.11f);
        drive_trigger_fsm.switchState(drive_trigger_state);
        player_trigger_fsm.switchState(player_trigger_state);
    }
    private void enter_pushing_mode() {
        pushing_vehicle = true;
        controller.steerAxis = "Horizontal";
        controller.shiftUpButton = "ShiftUp";
        controller.shiftDownButton = "ShiftDown";
        controller.clutchAxis = "Clutch";
        controller.handbrakeAxis = "Handbrake";
        controller.brakeAxis = "Brake";

        character_motor.enabled = false;
        character_controller.enabled = false;

        player.transform.SetParent(transform, true);

#if false
        /* Enter driving mode */
        player_current_vehicle.Value = vehicle_name;
        player_stop.Value = true;
#endif
    }
    private void exit_pushing_mode() {
        pushing_vehicle = false;
        controller.steerAxis = "None";
        controller.shiftUpButton = "None";
        controller.shiftDownButton = "None";
        controller.clutchAxis = "None";
        controller.handbrakeAxis = "None";
        controller.brakeAxis = "None";

        character_motor.enabled = true;
        character_controller.enabled = true;

        player.transform.SetParent(null, true);
        player.transform.eulerAngles = new Vector3(0, player.transform.eulerAngles.y, 0);

#if false
        /* Leave driving mode */
        player_current_vehicle.Value = "";
        player_stop.Value = false;
#endif
    }

    public static SphereCollider create_interaction_collider(Transform parent, Vector3 position, float radius, string name) {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.layer = LayerMask.NameToLayer("Dashboard");
        SphereCollider col = go.AddComponent<SphereCollider>();
        col.radius = radius;
        col.isTrigger = true;
        return col;
    }
}
