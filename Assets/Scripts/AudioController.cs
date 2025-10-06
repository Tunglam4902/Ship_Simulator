using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class AudioController : MonoBehaviour
{

    [SerializeField]
    private AudioSource BoatSound;
    [SerializeField]
    private AudioSource Ocean;
    [SerializeField]
    private GameObject cam;
    [SerializeField]
    private GameObject Boat;


    // Update is called once per frame
    private void Update()
    {
        if(GetComponent<ShipAlignNormal>()._playerControlled == true)
        {
            if (Keyboard.current.wKey.isPressed || Keyboard.current.sKey.isPressed || Keyboard.current.aKey.isPressed || Keyboard.current.dKey.isPressed)
                BoatSound.mute = false;
            else
                BoatSound.mute = true;
        }
        else
        {
            if((GetComponent<ShipAlignNormal>()._throttleBias != 0) || (GetComponent<ShipAlignNormal>()._steerBias != 0))
                BoatSound.mute = false;
            else
                BoatSound.mute = true;
        }
        bool isMoving = GetComponent<ShipAlignNormal>()._throttleBias != 0 || GetComponent<ShipAlignNormal>()._steerBias != 0;

        if (isMoving && !BoatSound.isPlaying)
            BoatSound.Play();
        else if (!isMoving && BoatSound.isPlaying)
            BoatSound.Stop();
    }
}
