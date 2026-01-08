using System;

namespace Code_Integration_VS
{
    public class ID_Objeto
    {
        public int Id;
        public double[] BoundingBox { get; set; }  // double[6] tal como te lo da HALCON
        public double[] Pose { get; set; }         // double[7]
        public long tiempo_Captura { get; set; }          // Marca de tiempo para seguimiento temporal
        public int Ultima_iteracion_visto {get; set; } // Iteracion en la que se vio por ultima vez
        public double Center_X { get; set; }
        public double Center_Y { get; set; }
        public double Height_Z { get; set; }
        public int Existe_Union_Mazarota { get; set; }

        public ID_Objeto(int id, double[] bb, double[] pose, int Iteracion_Actual, long tiempo_Actual, int existe_Union_Mazarota) //Class constructor
        {
            this.Id = id;
            this.BoundingBox = bb;
            this.Pose = pose;
            this.Ultima_iteracion_visto = Iteracion_Actual;
            this.tiempo_Captura = tiempo_Actual;
            this.Center_X = (bb[0] + bb[3]) / 2.0;
            this.Center_Y = (bb[1] + bb[4]) / 2.0;
            this.Height_Z = bb[5] - bb[2];
            this.Existe_Union_Mazarota = existe_Union_Mazarota;
        }
    }
}
