using System;
using UnityEngine;

namespace SolarSystem
{
    /// <summary>Orbit maths. Ecliptic (x, y, north) maps to Unity (x, z, y).</summary>
    public struct Orbit
    {
        const double Deg = Math.PI / 180;
        public double A, E, MeanAnomaly;
        double _px, _py, _pz, _qx, _qy, _qz;

        public static Orbit At(BodyInfo b, double daysSinceJ2000)
        {
            double T = daysSinceJ2000 / 36525;
            double El(int i) => b.Elements[i] + b.Rates[i] * T;
            double inc = El(2) * Deg, node = El(5) * Deg, peri = (El(4) - El(5)) * Deg;
            double m = (El(3) - El(4)) % 360;
            double cw = Math.Cos(peri), sw = Math.Sin(peri), cn = Math.Cos(node), sn = Math.Sin(node), ci = Math.Cos(inc), si = Math.Sin(inc);
            return new Orbit
            {
                A = El(0), E = El(1), MeanAnomaly = m * Deg,
                _px = cw * cn - sw * sn * ci, _py = cw * sn + sw * cn * ci, _pz = sw * si,
                _qx = -sw * cn - cw * sn * ci, _qy = -sw * sn + cw * cn * ci, _qz = cw * si
            };
        }

        public double EccentricAnomaly()
        {
            double x = MeanAnomaly + E * Math.Sin(MeanAnomaly);
            for (int i = 0; i < 8; i++)
            {
                double d = (x - E * Math.Sin(x) - MeanAnomaly) / (1 - E * Math.Cos(x));
                x -= d;
                if (Math.Abs(d) < 1e-10) break;
            }
            return x;
        }

        /// <summary>Heliocentric position in AU for an eccentric anomaly.</summary>
        public Vector3 Position(double ecc)
        {
            double x = A * (Math.Cos(ecc) - E), y = A * Math.Sqrt(1 - E * E) * Math.Sin(ecc);
            return new Vector3((float)(_px * x + _qx * y), (float)(_pz * x + _qz * y), (float)(_py * x + _qy * y));
        }

        /// <summary>Equatorial right ascension/declination (degrees) to a Unity direction.</summary>
        public static Vector3 FromEquatorial(float ra, float dec)
        {
            double r = ra * Deg, d = dec * Deg, o = 23.43928 * Deg;
            double x = Math.Cos(d) * Math.Cos(r), y = Math.Cos(d) * Math.Sin(r), z = Math.Sin(d);
            return new Vector3((float)x, (float)(-y * Math.Sin(o) + z * Math.Cos(o)), (float)(y * Math.Cos(o) + z * Math.Sin(o)));
        }
    }
}
