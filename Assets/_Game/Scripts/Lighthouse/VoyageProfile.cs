using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // Perfil de velocidad de un viaje del faro en línea recta (F4-02): acelera, navega a velocidad de crucero y frena
    // hasta pararse justo en el destino (trapecio; si el viaje es corto, triángulo).
    // Funciones puras: distancia recorrida y velocidad a partir del tiempo desde la salida, la distancia total, la
    // velocidad de crucero y la aceleración. Host y clientes calculan lo mismo con el mismo estado de red.
    // Propiedad que usa HostHalt: las fases de aceleración y crucero no dependen de la distancia total, así que acortar
    // el viaje a s(t) + v(t)²/2a empieza a frenar exactamente en t, sin saltos.
    public static class VoyageProfile
    {
        // Duración total (s) de un viaje de 'distance' m.
        public static float Duration(float distance, float cruiseSpeed, float acceleration)
        {
            if (distance <= 0f || cruiseSpeed <= 0f || acceleration <= 0f)
            {
                return 0f;
            }
            var rampTime = cruiseSpeed / acceleration;
            if (distance < cruiseSpeed * rampTime)
            {
                return 2f * Mathf.Sqrt(distance / acceleration); // triángulo: no llega al crucero
            }
            return distance / cruiseSpeed + rampTime;
        }

        // Distancia recorrida (m) 'elapsed' s después de salir.
        public static float Distance(double elapsed, float distance, float cruiseSpeed, float acceleration)
        {
            if (elapsed <= 0d || distance <= 0f)
            {
                return 0f;
            }
            var total = Duration(distance, cruiseSpeed, acceleration);
            var t = (float)elapsed;
            if (t >= total)
            {
                return distance;
            }
            var rampTime = cruiseSpeed / acceleration;
            if (distance < cruiseSpeed * rampTime)
            {
                var peak = total * 0.5f;
                if (t <= peak)
                {
                    return 0.5f * acceleration * t * t;
                }
                var left = total - t;
                return distance - 0.5f * acceleration * left * left;
            }
            if (t <= rampTime)
            {
                return 0.5f * acceleration * t * t;
            }
            if (t <= total - rampTime)
            {
                return 0.5f * acceleration * rampTime * rampTime + cruiseSpeed * (t - rampTime);
            }
            var remaining = total - t;
            return distance - 0.5f * acceleration * remaining * remaining;
        }

        // Velocidad (m/s) 'elapsed' s después de salir.
        public static float Speed(double elapsed, float distance, float cruiseSpeed, float acceleration)
        {
            if (elapsed <= 0d || distance <= 0f)
            {
                return 0f;
            }
            var total = Duration(distance, cruiseSpeed, acceleration);
            var t = (float)elapsed;
            if (t >= total)
            {
                return 0f;
            }
            var rampTime = cruiseSpeed / acceleration;
            if (distance < cruiseSpeed * rampTime)
            {
                var peak = total * 0.5f;
                return acceleration * (t <= peak ? t : total - t);
            }
            if (t <= rampTime)
            {
                return acceleration * t;
            }
            if (t <= total - rampTime)
            {
                return cruiseSpeed;
            }
            return acceleration * (total - t);
        }

        // Distancia total más corta que frena hasta parar empezando en 'elapsed' (sin cambiar lo recorrido hasta ahí).
        // Si ya está frenando o ha llegado, devuelve la distancia original.
        public static float StopDistance(double elapsed, float distance, float cruiseSpeed, float acceleration)
        {
            if (elapsed <= 0d)
            {
                return 0f;
            }
            var s = Distance(elapsed, distance, cruiseSpeed, acceleration);
            var v = Speed(elapsed, distance, cruiseSpeed, acceleration);
            return Mathf.Min(distance, s + v * v / (2f * acceleration));
        }
    }
}
