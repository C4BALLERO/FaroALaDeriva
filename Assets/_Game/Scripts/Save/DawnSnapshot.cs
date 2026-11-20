using System;
using FaroALaDeriva.Lighthouse;
using UnityEngine;

namespace FaroALaDeriva.Save
{
    // Instantánea del amanecer (F3-09): lo mínimo para repetir la noche. Solo vive en la memoria del host
    // (NightRetry la toma al empezar cada Amanecer). No se escribe en disco.
    // F4-13 (guardado al amanecer) la reutilizará como núcleo del guardado: añadirá inventarios, cofre, pisos, islas...
    // Hoy guarda: día, combustible, integridad y pisos del faro (F3-12). La fase es siempre Amanecer.
    // Los pisos se guardan para F4-13 pero ApplyTo NO los devuelve: el material ya se gastó (los inventarios no se
    // restauran al repetir la noche) y un piso no se pierde por la Bruma.
    [Serializable]
    public struct DawnSnapshot
    {
        public bool Valid;
        // Día del amanecer (la noche que se repite es la de este día).
        public int Day;
        public float Fuel;
        public float Integrity;
        // Pisos construidos al amanecer (LighthouseFloors.Floors). Solo informativo hasta F4-13.
        public int Floors;
        // Tick en que se tomó (registro).
        public int Tick;

        public static DawnSnapshot Capture(int day, LighthouseState lighthouse, int tick)
        {
            if (lighthouse == null || !lighthouse.IsReady)
            {
                return default;
            }
            return new DawnSnapshot
            {
                Valid = true,
                Day = Mathf.Max(1, day),
                Fuel = lighthouse.Fuel,
                Integrity = lighthouse.Integrity,
                Floors = LighthouseFloors.CurrentFloors,
                Tick = tick
            };
        }

        // Host: devuelve el faro a la instantánea. Una integridad guardada a 0 (no debería pasar) vuelve al máximo.
        public bool ApplyTo(LighthouseState lighthouse)
        {
            if (!Valid || lighthouse == null || !lighthouse.IsReady || !lighthouse.HasStateAuthority)
            {
                return false;
            }
            var integrity = Integrity > 0f ? Integrity : lighthouse.IntegrityMax;
            return lighthouse.HostSetFuel(Fuel) & lighthouse.HostSetIntegrity(integrity);
        }

        public override string ToString() => Valid
            ? $"amanecer del día {Day}: combustible {Fuel:0.##}, integridad {Integrity:0.##}, pisos {Floors} (tick {Tick})"
            : "(sin instantánea)";
    }
}
