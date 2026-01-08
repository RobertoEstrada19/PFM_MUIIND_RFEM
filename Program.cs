using HalconDotNet;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace Code_Integration_VS
{
    internal class Program
    {

        static List<ID_Objeto> IDs_Objetos = new List<ID_Objeto>();
        static int siguiente_ID = 1;
        static int iteracion_Actual = 0;
        static double velocidad_Cinta = 0; // m/s
        
        static void Main(string[] args)
        {

            //-------------------------------------------------------------
            //CARGAR EL ARCHIVO STL DE REFERENCIA 3D DE PIEZA A ANALIZAR (PRISMA)
            //-------------------------------------------------------------

            string file_name_model_3d = @"C:\Users\roberto.estrada\OneDrive\BETSAIDE\Proyecto_Vision\PROYECTO_TFM - MUIIND - VISUAL STUDIO\Achivos de lectura\Prisma.stl";
            //static string file_name_model_3d = @"C:\Users\roberto.estrada\OneDrive\BETSAIDE\Proyecto_Vision\PROYECTO_TFM - MUIIND - VISUAL STUDIO\Achivos de lectura\Hexagono.stl";

            HTuple fileName3D = new HTuple(file_name_model_3d);
            HTuple units = new HTuple("mm");

            //Cargar el archivo STL de referencia 3D con centrado en el origen de coordenadas
            HOperatorSet.ReadObjectModel3d(fileName3D, units, new HTuple(), new HTuple(), out HTuple Hexagono_pre, out HTuple Status1);

            // -----------------------ESTO ES PORQUE EL PRISMA NO ESTABA CENTRADO-------------------------------------
            HOperatorSet.GetObjectModel3dParams(Hexagono_pre, "bounding_box1", out HTuple boundingBox_HexagonoSTL);

            // Cálculo del centroide; boundingBox = [minx, miny, minz, maxx, maxy, maxz]
            double centerX = (boundingBox_HexagonoSTL[0].D + boundingBox_HexagonoSTL[3].D) / 2.0;
            double centerY = (boundingBox_HexagonoSTL[1].D + boundingBox_HexagonoSTL[4].D) / 2.0;
            double centerZ = (boundingBox_HexagonoSTL[2].D + boundingBox_HexagonoSTL[5].D) / 2.0;

            // Centrar el modelo 3D en el origen de coordenadas
            HOperatorSet.HomMat3dIdentity(out HTuple Hom_Transf_Matrix); // Matriz de transformación identidad
            HOperatorSet.HomMat3dTranslate(Hom_Transf_Matrix, -centerX, -centerY, -centerZ, out HTuple Hom_Transf_Matrix_Centered); //Matriz de transformación para centrar el modelo
            HOperatorSet.AffineTransObjectModel3d(Hexagono_pre, Hom_Transf_Matrix_Centered, out Hexagono_pre); // Aplicar transformación de centrado al modelo 3D
            // -------------------------------------------------------------------------------------------------------

            //Crear modelo de superficie 3D a partir del STL cargado
            HOperatorSet.CreateSurfaceModel(Hexagono_pre, 0.03, "model_invert_normals", "true", out HTuple Hexagono_post_superficie);

            //-------------------------------------------------------------
            //CARGAR EL ARCHIVO STL DE REFERENCIA 3D DE PIEZA COMPLETA CON MAZAROTA (PERIPHERALS)
            //-------------------------------------------------------------

            string file_name_model_3d_Peripherals = @"C:\Users\roberto.estrada\OneDrive\BETSAIDE\Proyecto_Vision\PROYECTO_TFM - MUIIND - VISUAL STUDIO\Achivos de lectura\Hexagono.stl";
            HTuple fileName3D_Peripherals = new HTuple(file_name_model_3d_Peripherals);
            HTuple units_Peripherals = new HTuple("mm");

            //Cargar el archivo STL de referencia 3D con centrado en el origen de coordenadas
            HOperatorSet.ReadObjectModel3d(fileName3D_Peripherals, units_Peripherals, new HTuple(), new HTuple(), out HTuple Hexagono_pre_Peripherals, out HTuple Status1_Peripherals); 

            //Crear modelo de superficie 3D a partir del STL cargado
            HOperatorSet.CreateSurfaceModel(Hexagono_pre_Peripherals, 0.03, "model_invert_normals", "true", out HTuple Hexagono_post_superficie_Peripherals);


            //-------------------------------------------------------------
            //CONFIGURAR Y ABRIR CÁMARA
            //-------------------------------------------------------------

            string device_id = "48b02dfc29f0_Photoneo_MotionCam3DColorM";
            string user_configuration = "UserSet1";

            Machine_Vision_Module_ns.Machine_Vision_Module_pn.sensor_configuration(
                device_id,
                user_configuration,
                out HTuple acq_handle, // ac_handle nos da el handle de la cámara, un handle es un identificador único para acceder a un recurso específico en este caso la cámara.
                out HTuple current_userset, // No se utiliza
                out HTuple output_mode, // No se utiliza
                out HTuple packet_size_before, // No se utiliza
                out HTuple packet_size_after); // No se utiliza

            //-------------------------------------------------------------
            //DISPARAR Y PROCESAR IMAGENES
            //-------------------------------------------------------------

            while (true)
            {
                iteracion_Actual++; // Incrementar el contador de iteraciones

                HOperatorSet.GrabImageStart(acq_handle, -1); // Iniciar la adquisición de imagen

                long captura_de_Tiempo = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); // milisegundos desde 1970-01-01

                HOperatorSet.SetFramegrabberParam(acq_handle, "TriggerSoftware", 1);

                HObject payload = new HObject();
                HObject region = new HObject();
                HObject contour = new HObject();
                HTuple data;

                HOperatorSet.GrabDataAsync(
                    out payload, // HObject que contiene los datos adquiridos
                    out region, //No se utiliza
                    out contour, //No se utiliza
                    acq_handle,
                    5000, // HALCON esperará hasta 5000 ms para recibir los datos de la cámara
                    out data
                );

                HTuple numChannels = new HTuple();
                HOperatorSet.CountObj(payload, out numChannels);
                int count = numChannels.I; //I → Extrae un int de HTuple

                //Canales de la imagen

                HObject intensity = new HObject();
                HObject intensity_red = new HObject();
                HObject intensity_green = new HObject();
                HObject intensity_blue = new HObject();
                HObject intensity_gray = new HObject();
                HObject pointcloud_x = new HObject();
                HObject pointcloud_y = new HObject();
                HObject pointcloud_z = new HObject();
                HTuple rows = new HTuple();
                HTuple columns = new HTuple();
                HTuple intensity_values = new HTuple();

                Machine_Vision_Module_ns.Machine_Vision_Module_pn.channels_acquisition(
                    payload,
                    out intensity,
                    out intensity_red,
                    out intensity_green,
                    out intensity_blue,
                    out intensity_gray,
                    out pointcloud_x,
                    out pointcloud_y,
                    out pointcloud_z,
                    out rows,
                    out columns,
                    out intensity_values);


                // Generar modelo 3D de la escena a partir de la nube de puntos capturada
                HTuple scene_object_model_3d = new HTuple();
                HOperatorSet.XyzToObjectModel3d(pointcloud_x, pointcloud_y, pointcloud_z, out scene_object_model_3d);

                //-------------------------------------------------------------
                //APLICAR SISTEMA DE COORDENADAS PHOXI A LA NUBE DE PUNTOS DE LA ESCENA
                //-------------------------------------------------------------

                //Valores de la matriz de transformación de PhoXi (sistema de coordenadas del patrón de calibración)
                HTuple HomMat3D = new HTuple(new double[]
                {
                1.000,  -0.006, -0.008, 307.343,
               -0.004,  -0.978,  0.208, -31.339,
               -0.009,  -0.208, -0.978, 876.472
                });

                //Aplicar matriz de transformación a la nube de la escena para pasarlo al sistema de coordenadas de PhoXi
                HTuple scene_object_model_3d_aligned = new HTuple();
                HOperatorSet.AffineTransObjectModel3d(scene_object_model_3d, HomMat3D, out scene_object_model_3d_aligned);

                // Escalar la nube de puntos alineada

                HTuple identity_matrix = new HTuple();
                HOperatorSet.HomMat3dIdentity(out identity_matrix);

                HTuple scaled_identity_matrix = new HTuple();
                HOperatorSet.HomMat3dScale(identity_matrix, 0.001, 0.001, 0.001, 0, 0, 0, out scaled_identity_matrix);

                HTuple scene_object_model_3d_aligned_scaled = new HTuple();
                HOperatorSet.AffineTransObjectModel3d(scene_object_model_3d_aligned, scaled_identity_matrix, out scene_object_model_3d_aligned_scaled);

                // Obtenemos información de el bounding box de la nube de puntos alineada y escalada
                HTuple Scene_Bounding_Box = new HTuple();
                HOperatorSet.GetObjectModel3dParams(scene_object_model_3d_aligned_scaled, "bounding_box1", out Scene_Bounding_Box);


                //-------------------------------------------------------------
                // FILTRADO DEL SUELO EN LA NUBE DE PUNTOS DE LA ESCENA
                //-------------------------------------------------------------

                float suelo_min = 0.0001f; // en metros
                float suelo_max = 0.85f;   // en metros
                HTuple scene_object_model_3d_aligned_scaled_clean = new HTuple();

                HOperatorSet.SelectPointsObjectModel3d(scene_object_model_3d_aligned_scaled, "point_coord_z", suelo_min, suelo_max, out scene_object_model_3d_aligned_scaled_clean);

                // Obtenemos información sobre la cantidad de puntos obtenida

                HTuple cantidad_Puntos_Nube = new HTuple();
                HOperatorSet.GetObjectModel3dParams(scene_object_model_3d_aligned_scaled_clean, "num_points", out cantidad_Puntos_Nube);
                if (cantidad_Puntos_Nube < 6000)
                {
                    Console.WriteLine("Escena vacía o no válida. Se omite iteración.");
                    continue; // Si hay menos de 5000 puntos en la nube, saltar a la siguiente iteración
                }


                //Cálculo de normales sobre la escena 3D
                HTuple scene_object_model_3d_aligned_scaled_clean_withNormals = new HTuple();
                HOperatorSet.SurfaceNormalsObjectModel3d(scene_object_model_3d_aligned_scaled_clean, "mls", new HTuple(), new HTuple(), out scene_object_model_3d_aligned_scaled_clean_withNormals);


                //------------------------------------------------------------------------------------------------------------------


                //-------------------------------------------------------------
                // 1. REGISTRO 3D - BUSQUEDA DE LA SUPERFICIE DE INTERÉS EN LA ESCENA  - EN CADA ITERACIÓN -
                //-------------------------------------------------------------

                //Buscamos la superficie de interés dentro de la escena (modelo respecto al entorno de la escena) → Transformaciones partiendo del modelo base hacia la escena
                HTuple Poses_finded = new HTuple();
                HTuple Score = new HTuple();
                HTuple SurfaceMatchingResultID = new HTuple();

                HOperatorSet.FindSurfaceModel(
                Hexagono_post_superficie,
                scene_object_model_3d_aligned_scaled_clean_withNormals,
                0.02,                                       // Decreasing RelSamplingDistance leads to more sampled points, and in turn to a more stable but slower matching: distancia entre puntos muestreados (0<value<1).
                0.9,                                        // Increasing KeyPointFraction means that more key points are selected from the scene, resulting in a slower but more stable matching: % de keypoints (0<value<1).
                0.17,                                        // Only matches with a score exceeding the value of MinScore are returned: umbral mínimo para aceptar un match (0<value<1).
                "true",
                new HTuple(new string[] { "num_matches", "sparse_pose_refinement", "dense_pose_refinement" }),
                new HTuple(new HTuple[] { new HTuple(20), new HTuple("true"), new HTuple("true") }),
                out Poses_finded,
                out Score,
                out SurfaceMatchingResultID
                );

                if (Poses_finded.TupleLength() == 0)
                {
                    Console.WriteLine("No se detectó ninguna pieza base.");
                    continue;
                }
                    

                //-------------------------------------------------------------
                // 2. REGISTRO 3D - BUSQUEDA DE LA SUPERFICIE DE INTERÉS EN LA ESCENA (PERIFÉRICOS) - EN CADA ITERACIÓN -
                //-------------------------------------------------------------

                //Buscamos la superficie de interés dentro de la escena (modelo respecto al entorno de la escena) → Transformaciones partiendo del modelo base hacia la escena
                HTuple Poses_finded_Peripherals = new HTuple();
                HTuple Score_Peripherals = new HTuple();
                HTuple SurfaceMatchingResultID_Peripherals = new HTuple();

                HOperatorSet.FindSurfaceModel(
                Hexagono_post_superficie_Peripherals,
                scene_object_model_3d_aligned_scaled_clean_withNormals,
                0.02, // Disminuir RelSamplingDistance → más puntos muestreados, más estable pero matching más lento: distancia entre puntos muestreados (0<value<1).
                0.9,  // Incrementar KeyPointFraction → mientras más puntos de la escena son seleccionados, resulta en un matching más estable pero más lento: % de keypoints (0<value<1).
                0.15, // Solo matches con score mayor al valor de MinScore son retornados: umbral mínimo para aceptar un match (0<value<1).
                "true",
                new HTuple(new string[] { "num_matches", "sparse_pose_refinement", "dense_pose_refinement" }),
                new HTuple(new HTuple[] { new HTuple(20), new HTuple("true"), new HTuple("true") }),
                out Poses_finded_Peripherals,
                out Score_Peripherals,
                out SurfaceMatchingResultID_Peripherals
                );

                //if (Poses_finded_Peripherals.TupleLength() == 0)
                  //  continue;

                //-------------------------------------------------------------
                // APLICACIÓN DE POSES OBTENIDAS A LOS MODELOS 3D (REFERENCIA Y REFERENCIA CON MAZAROTA) - EN CADA ITERACIÓN -
                //-------------------------------------------------------------

                // Aplicamos las poses obtenidas al modelo 3D de referencia 
                HTuple ObjectModel3D_Transformed = new HTuple(); //Modelo de referencia 3D transformado
                HOperatorSet.RigidTransObjectModel3d(Hexagono_pre, Poses_finded, out ObjectModel3D_Transformed);

                // Aplicamos las poses obtenidas a la nube de puntos del modelo 3D de la pieza con mazarota
                HTuple ObjectModel3D_Peripherals_Trans = new HTuple();
                HOperatorSet.RigidTransObjectModel3d(Hexagono_pre_Peripherals, Poses_finded_Peripherals, out ObjectModel3D_Peripherals_Trans);

                //-------------------------------------------------------------
                // EXTRACCIÓN DE DATOS DE LAS POSES ENCONTRADAS DE LOS OBJETOS  - EN CADA ITERACIÓN PARA IDENTIFICACIÓN DE PERIFÉRICO -
                //-------------------------------------------------------------

                // 1. Extracción de las poses de los objetos encontrados

                int poses_lenght = Poses_finded.TupleLength();  // Largo del array de poses encontradas (todas las poses encontradas)

                double[] array_Poses = new double[poses_lenght];  //Creación de un array de double para almacenar las poses encontradas

                for (int i = 0; i < poses_lenght; i++)
                {
                    array_Poses[i] = Poses_finded[i].D; // Array de todas las poses encontradas convertido a double[]
                }

                List<double[]> poses_List = new List<double[]>(); // 2. Lista donde se almacenan arrays de las poses individuales (cada pose tiene 7 valores)

                for (int i = 0; i < array_Poses.Length; i += 7) //Pose cada 7 valores
                {
                    double[] pose_i = new double[7];

                    for (int j = 0; j < 7; j++)
                    {
                        pose_i[j] = array_Poses[i + j];
                    }

                    poses_List.Add(pose_i);
                }
                // 2. Extracción de las poses de los objetos con periféricos encontrados

                int poses_lenght_Peripherals = Poses_finded_Peripherals.TupleLength();  // Largo del array de poses encontradas (todas las poses encontradas)

                double[] array_Poses_Peripherals = new double[poses_lenght_Peripherals];  //Creación de un array de double para almacenar las poses encontradas

                for (int i = 0; i < poses_lenght_Peripherals; i++)
                {
                    array_Poses_Peripherals[i] = Poses_finded_Peripherals[i].D; // Array de todas las poses encontradas convertido a double[]
                }

                List<double[]> poses_List_Peripherals = new List<double[]>(); // 2. Lista donde se almacenan arrays de las poses individuales (cada pose tiene 7 valores)

                for (int i = 0; i < array_Poses_Peripherals.Length; i += 7) //Pose cada 7 valores
                {
                    double[] pose_i_Peripherals = new double[7];

                    for (int j = 0; j < 7; j++)
                    {
                        pose_i_Peripherals[j] = array_Poses_Peripherals[i + j];
                    }

                    poses_List_Peripherals.Add(pose_i_Peripherals);
                }


                //-------------------------------------------------------------
                // COMPARACIÓN ENTRE POSES DE OBJETO A ANALIZAR VS OBJETO_PERIFÉRICOS - EN CADA ITERACIÓN -
                //-------------------------------------------------------------

                List<int> existencia_De_Perifericos = Comprobacion_De_Existencia_De_Perifericos(poses_List, poses_List_Peripherals);

                //-------------------------------------------------------------
                // EXTRACCIÓN DE LOS BOUNDING BOXES DE LOS MODELOS 3D REGISTRADOS  - EN CADA ITERACIÓN PARA SEGUIMIENTO -
                //-------------------------------------------------------------

                // 1. Extracción de las bounding boxes de los objetos encontrados

                HTuple Finded_Bounding_Boxes = new HTuple();
                HOperatorSet.GetObjectModel3dParams(ObjectModel3D_Transformed, "bounding_box1", out Finded_Bounding_Boxes); //BB de todos los objetos encontrados

                int bb_lenght = Finded_Bounding_Boxes.TupleLength();  // Largo del array de bb encontradas (todas las bb encontradas sin formato, solo una lista de 6 en 6 valores consecutivos)
                double[] array_bb = new double[bb_lenght];  //Creación de un array de double para almacenar las bb encontradas

                for (int i = 0; i < bb_lenght; i++)
                {
                    array_bb[i] = Finded_Bounding_Boxes[i].D; // Almacenar en array todas las bb encontradas convertidas a double[]
                }

                List<double[]> bb_List = new List<double[]>(); // 1. Lista donde se almacenan arrays de las bb individuales (cada bb tiene 6 valores)

                for (int i = 0; i < array_bb.Length; i += 6) //Bounding box cada 6 valores
                {
                    double[] bounding_box_i = new double[6];

                    for (int j = 0; j < 6; j++)
                    {
                        bounding_box_i[j] = array_bb[i + j];
                    }

                    bb_List.Add(bounding_box_i);
                }

                // 2. Extracción de las bounding boxes de los objetos con periféricos encontrados

                HTuple Finded_Bounding_Boxes_Peripherals = new HTuple();
                HOperatorSet.GetObjectModel3dParams(ObjectModel3D_Peripherals_Trans, "bounding_box1", out Finded_Bounding_Boxes_Peripherals); //BB de todos los objetos encontrados

                int bb_lenght_Peripherals = Finded_Bounding_Boxes_Peripherals.TupleLength();  // Largo del array de bb encontradas (todas las bb encontradas sin formato, solo una lista de 6 en 6 valores consecutivos)
                double[] array_bb_Peripherals = new double[bb_lenght_Peripherals];  //Creación de un array de double para almacenar las bb encontradas

                for (int i = 0; i < bb_lenght_Peripherals; i++)
                {
                    array_bb_Peripherals[i] = Finded_Bounding_Boxes_Peripherals[i].D; // Almacenar en array todas las bb encontradas convertidas a double[]
                }

                List<double[]> bb_List_Peripherals = new List<double[]>(); // 1. Lista donde se almacenan arrays de las bb individuales (cada bb tiene 6 valores)

                for (int i = 0; i < array_bb_Peripherals.Length; i += 6) //Bounding box cada 6 valores
                {
                    double[] bounding_box_i_Peripherals = new double[6];

                    for (int j = 0; j < 6; j++)
                    {
                        bounding_box_i_Peripherals[j] = array_bb_Peripherals[i + j];
                    }

                    bb_List_Peripherals.Add(bounding_box_i_Peripherals);
                }


                //-------------------------------------------------------------
                // ASIGNACIÓN DE PARÁMETROS A LOS OBJETOS DETECTADOS - EN CADA ITERACIÓN -
                //-------------------------------------------------------------

                // Aseguramos que el lsitado de piezas detectadas no sea 0 en esta iteración
                int n = Math.Min(bb_List.Count, poses_List.Count);

                if (n == 0)
                {
                    Console.WriteLine("No hay objetos válidos en esta iteración.");
                    continue;
                }

                //Guardado de objetos trackeados en clase externa
                for (int i = 0; i < n; i++)
                {
                    double[] bb = bb_List[i];
                    double[] pose = poses_List[i];
                    int Iteracion_Actual = iteracion_Actual;
                    long tiempoActual = captura_de_Tiempo; // milisegundos desde 1970-01-01
                    int existencia_Uniones_Perifericos = existencia_De_Perifericos[i];


                    ID_Objeto objeto_caracterizado = new ID_Objeto(siguiente_ID++, bb, pose, Iteracion_Actual, tiempoActual, existencia_Uniones_Perifericos);

                    //Comparación entre anterior lista de objetos y los nuevos detectados (devuelve true si el objeto ya existía en la lista y actualiza el objeto actual si éste ya existía)
                    bool ID_Existe_En_Listado = Existe_en_Listado(IDs_Objetos, objeto_caracterizado, velocidad_Cinta);

                    if (!ID_Existe_En_Listado)
                    {
                        IDs_Objetos.Add(objeto_caracterizado); //Agregamos el objeto caracterizado a la lista de objetos
                    }

                }
                Console.WriteLine($"LISTA DE OBJETOS EN ITERACIÓN: {iteracion_Actual} \n");

                for (int i = 0; i < IDs_Objetos.Count; i++)
                {
                    ID_Objeto objeto_i = IDs_Objetos[i];

                    Console.WriteLine($"ID: {objeto_i.Id}");
                    Console.WriteLine($"Presencia de mazarota: {objeto_i.Existe_Union_Mazarota}");

                    double Tx = objeto_i.Pose[0];
                    double Ty = objeto_i.Pose[1];
                    double Tz = objeto_i.Pose[2];
                    double Rx = objeto_i.Pose[3];
                    double Ry = objeto_i.Pose[4];
                    double Rz = objeto_i.Pose[5];

                    string[] labels = { "Tx (m)", "Ty (m)", "Tz (m)", "Rx (°)", "Ry (°)", "Rz (°)" };
                    
                    for (int j = 0; j < 6; j++)
                    {
                        Console.Write($"{labels[j]} = {objeto_i.Pose[j]:F3} ");
                    }
                    Console.WriteLine("\n");

                }

                Thread.Sleep(5000);   // 1000 ms = 1 segundo
            }

        }

        private static List<int> Comprobacion_De_Existencia_De_Perifericos(List<double[]> poses_List, List<double[]> poses_List_Peripherals)
        {
            List<int> existencia_De_Perifericos = new List<int>(poses_List.Count);

            // Función para comparar si dos valores son aproximadamente iguales dentro de una tolerancia
            bool Aproximadamente_Iguales(double valor, double referencia, double tolerancia)
            {
                return Math.Abs(valor - referencia) <= tolerancia;
            }

            double tolerancia_traslacion = 0.03; // cm de tolerancia en posición
            double tolerancia_rotacion = 5.0; // grados de tolerancia en orientación

            for (int t = 0; t < poses_List.Count; t++) // Iterar sobre las poses de los objetos detectados sin periféricos

            {

                bool tiene_Perifericos = false;


                for (int k = 0; k < poses_List_Peripherals.Count; k++) // Iterar sobre las poses de los objetos con periféricos detectados
                {
                    bool Semeganza_X = Aproximadamente_Iguales(poses_List[t][0], poses_List_Peripherals[k][0], tolerancia_traslacion); // X
                    bool Semeganza_Y = Aproximadamente_Iguales(poses_List[t][1], poses_List_Peripherals[k][1], tolerancia_traslacion); // Y
                    bool Semeganza_Z = Aproximadamente_Iguales(poses_List[t][2], poses_List_Peripherals[k][2], tolerancia_traslacion); // Z
                                                                                                                                       //bool Semeganza_Rot_X = Aproximadamente_Iguales(poses_List[t][3], poses_List_Peripherals[k][3], tolerancia_rotacion); // Rot X
                                                                                                                                       //bool Semeganza_Rot_Y = Aproximadamente_Iguales(poses_List[t][4], poses_List_Peripherals[k][4], tolerancia_rotacion); // Rot Y

                    bool condicion_Semejanza = Semeganza_X && Semeganza_Y && Semeganza_Z;


                    if (condicion_Semejanza) // Solo debe salir una coincidencia por pieza sin periféricos detectada respecto a las piezas con periféricos
                    {
                        // Las poses son aproximadamente iguales

                        existencia_De_Perifericos.Add(1); // Añadir indicador de existencia de periféricos
                        tiene_Perifericos = true; 
                        break;
                    }
                }

                if (!tiene_Perifericos) // Si no se añadió ningún valor en la iteración actual
                {
                    // No se encontró ninguna pose aproximadamente igual
                    existencia_De_Perifericos.Add(0); // No hay mazarota en la pieza t
                }
            }
            return existencia_De_Perifericos;
        }

        //Esto era para importar los puntos seleccionados desde un JSON y crear un modelo 3D a partir de ellos pero esto ya no se usó
        private static HTuple Crear_Modelo_3D_Puntos_Seleccionados(string ruta_JSON)
        {
            string puntos_STL_JSON = File.ReadAllText(ruta_JSON);
            List<double[]> puntos_STL_seleccionados = JsonConvert.DeserializeObject<List<double[]>>(puntos_STL_JSON); // Deserializar JSON a lista de arrays de double[3]

            List<double> xs = new List<double>();
            List<double> ys = new List<double>();
            List<double> zs = new List<double>();

            foreach (var p in puntos_STL_seleccionados)
            {
                xs.Add(p[0]);
                ys.Add(p[1]);
                zs.Add(p[2]);
            }
            //Convertir listas a HTuple
            HTuple tupleX = new HTuple(xs.ToArray());
            HTuple tupleY = new HTuple(ys.ToArray());
            HTuple tupleZ = new HTuple(zs.ToArray());

            //Convertir puntos seleccionados a un modelo 3D
            HTuple selected_stl_PointsModel = new HTuple();

            HOperatorSet.GenObjectModel3dFromPoints(
                tupleX,
                tupleY,
                tupleZ,
                out selected_stl_PointsModel
            );

            // Crear matriz identidad
            HTuple homMat_points;
            HOperatorSet.HomMat3dIdentity(out homMat_points);

            // Escala 0.001 en X, Y, Z (mm → m)
            HOperatorSet.HomMat3dScale(homMat_points, 0.001, 0.001, 0.001, 0, 0, 0, out homMat_points);

            // Aplicar escala al ObjectModel3D para pasar de mm a m
            HTuple selected_stl_PointsModel_m;
            HOperatorSet.AffineTransObjectModel3d(selected_stl_PointsModel, homMat_points, out selected_stl_PointsModel_m);
            return selected_stl_PointsModel_m;
        }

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

             //   bool ambos_Tienen_Perifericos = (objeto_Actual.Existe_Union_Mazarota == 1) && (objeto_Listado.Existe_Union_Mazarota == 1);


                //if (objeto_Ya_Existe && ambos_Tienen_Perifericos)
                if (objeto_Ya_Existe)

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
