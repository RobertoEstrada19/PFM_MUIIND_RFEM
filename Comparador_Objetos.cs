using HalconDotNet;
using System;
using System.Collections.Generic;

namespace Code_Integration_VS
{
    public static class Comparador_Objetos
    {
        public static bool Existe_en_Listado(List<ID_Objeto> IDs_Objetos, ID_Objeto objeto_Actual, double velocidad_Cinta)
        {
            double tolerancia_X = 0.02;          // Tolerancia en la comparación de posiciones X, Y, Z (en m)   
            double tolerancia_Y = 0.02;
            double tolerancia_Z = 0.02;
            bool ID_Ya_Guardado = false;


            foreach (ID_Objeto objeto_Listado in IDs_Objetos) //Evaluamos si en nuestra lista de objetos registrados existe el objeto actual
            {
                double diferencia_Tiempos = (objeto_Actual.tiempo_Captura - objeto_Listado.tiempo_Captura) / 1000.0; // Diferencia de tiempos en segundos
                double desplazamiento_X_Cinta = velocidad_Cinta * diferencia_Tiempos; // Desplazamiento en X debido al movimiento de la cinta

                bool centros_X_Iguales =
                    objeto_Actual.Center_X >= objeto_Listado.Center_X + desplazamiento_X_Cinta - tolerancia_X &&
                    objeto_Actual.Center_X <= objeto_Listado.Center_X + desplazamiento_X_Cinta + tolerancia_X;

                bool centros_Y_Iguales =
                    objeto_Actual.Center_Y >= objeto_Listado.Center_Y - tolerancia_Y &&
                    objeto_Actual.Center_Y <= objeto_Listado.Center_Y + tolerancia_Y;

                bool alturas_Z_iguales =
                    objeto_Actual.Height_Z >= objeto_Listado.Height_Z - tolerancia_Z &&
                    objeto_Actual.Height_Z <= objeto_Listado.Height_Z + tolerancia_Z;

                bool objeto_Ya_Existe = centros_X_Iguales && centros_Y_Iguales && alturas_Z_iguales;

                if (objeto_Ya_Existe)
                {
                    objeto_Listado.BoundingBox = objeto_Actual.BoundingBox; // Actualizar la BoundingBox del objeto registrado
                    objeto_Listado.Pose = objeto_Actual.Pose; // Actualizar la Pose del objeto registrado
                    objeto_Listado.Ultima_iteracion_visto = objeto_Actual.Ultima_iteracion_visto;
                    objeto_Listado.tiempo_Captura = objeto_Actual.tiempo_Captura; // Actualizar el tiempo de captura
                    objeto_Listado.Center_X = objeto_Actual.Center_X; // Actualizar la posición X del objeto registrado
                    objeto_Listado.Center_Y = objeto_Actual.Center_Y; // Actualizar la posición Y del objeto registrado
                    objeto_Listado.Height_Z = objeto_Actual.Height_Z; // Actualizar la altura Z del objeto 

                    ID_Ya_Guardado = true;
                    break; // Salir del bucle si se encuentra una coincidencia
                }
            }
            return ID_Ya_Guardado;
        }
    }
}


