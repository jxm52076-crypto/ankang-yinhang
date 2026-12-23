using System;
using System.Collections.Generic;
using System.Text;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using SuperMap.Data;
using SuperMap.UI;
using SuperMap.Mapping;
using SuperMap.Analyst.NetworkAnalyst;


namespace WindowsFormsApplication1
{
    class path
    {
        private static String m_datasetName = "BuildNetwork";
        private static String m_nodeID = "SmNodeID";
        private static String m_edgeID = "SmEdgeID";
        private SelectMode m_selectMode;
        private MapControl m_mapControl;
        private Workspace m_workspace;
        private DatasetVector m_datasetLine;
        private DatasetVector m_datasetPoint;
        private Layer m_layerLine;
        private Layer m_layerPoint;
        private TrackingLayer m_trackingLayer;
        private Point2Ds m_Points;
        private GeoStyle m_style;
        private List<Int32> m_barrierNodes;
        private List<Int32> m_barrierEdges;
        private TransportationAnalyst m_analyst;
        private TransportationAnalystResult m_result;
        private DataGridView m_dataGridView;
        private Timer m_timer;
        private int m_count;
        private int m_flag;

        /// <summary>
        /// 选择模式枚举。
        /// </summary>
        public enum SelectMode
        {
            SelectPoint, SelectBarrier, None
        }

        /// <summary>
        /// 根据workspace、mapControl及DataGridView构造SampleRun对象。
        /// </summary>
        public path(Workspace workspace, MapControl mapControl)
        {
            m_workspace = workspace;
            m_mapControl = mapControl;


            m_mapControl.Map.Workspace = workspace;
            Initialize();
        }

        /// <summary>
        /// 打开网络数据集并初始化相应变量。
        /// </summary>
        private void Initialize()
        {
            //try
            //{
                //打开数据源,得到点线数据集
                DatasourceConnectionInfo connectionInfo = new DatasourceConnectionInfo(System.Windows.Forms.Application.StartupPath + "\\road.udb", "FindPath2D", "");
                connectionInfo.EngineType = EngineType.UDB;
                m_workspace.Datasources.Open(connectionInfo);
                m_datasetLine = (DatasetVector)m_workspace.Datasources[0].Datasets[m_datasetName];
                m_datasetPoint = m_datasetLine.ChildDataset;
                m_trackingLayer = m_mapControl.Map.TrackingLayer;
                m_trackingLayer.IsAntialias = true;

                //初始化各变量
                m_flag = 1;
                m_Points = new Point2Ds();
                m_style = new GeoStyle();
                m_barrierNodes = new List<Int32>();
                m_barrierEdges = new List<Int32>();
                m_selectMode = SelectMode.SelectPoint;

                m_timer = new Timer();
                m_timer.Interval = 200;
                m_timer.Enabled = false;

                //加载点数据集及线数据集并设置各自风格
                m_layerLine = m_mapControl.Map.Layers.Add(m_datasetLine, true);
                m_layerLine.IsSelectable = false;
                LayerSettingVector lineSetting = (LayerSettingVector)m_layerLine.AdditionalSetting;
                GeoStyle lineStyle = new GeoStyle();
                lineStyle.LineColor = Color.LightGray;
                lineStyle.LineWidth = 0.1;
                lineSetting.Style = lineStyle;

                m_layerPoint = m_mapControl.Map.Layers.Add(m_datasetPoint, true);
                LayerSettingVector pointSetting = (LayerSettingVector)m_layerPoint.AdditionalSetting;
                GeoStyle pointStyle = new GeoStyle();
                pointStyle.LineColor = Color.DarkGray;
                pointStyle.MarkerSize = new Size2D(2.5, 2.5);
                pointSetting.Style = pointStyle;

                //调整mapControl的状态
                m_mapControl.Action = SuperMap.UI.Action.Select;
                m_mapControl.Map.IsAntialias = true;
                m_mapControl.IsWaitCursorEnabled = false;
                m_mapControl.Map.Refresh();

                m_mapControl.MouseDown += new MouseEventHandler(m_mapControl_MouseDown);
                m_mapControl.GeometrySelected += new GeometrySelectedEventHandler(m_mapControl_GeometrySelected);
                m_timer.Tick += new EventHandler(m_timer_Tick);
                Load();

            //}
            //catch (Exception e)
            //{
            //    Trace.WriteLine(e.Message);
            //}
        }

        /// <summary>
        /// MapControl MouseDown事件。
        /// </summary>
        private void m_mapControl_MouseDown(object sender, MouseEventArgs e)
        {
            try
            {
                if (e.Button == MouseButtons.Left)
                {
                    Point point = new Point(e.X, e.Y);
                    Point2D mapPoint = m_mapControl.Map.PixelToMap(point);
                    if (m_mapControl.Map.Bounds.Contains(mapPoint))
                    {
                        if ((m_mapControl.Action == SuperMap.UI.Action.Select
                                || m_mapControl.Action == SuperMap.UI.Action.Select2)
                                && m_selectMode == SelectMode.SelectPoint)
                        {
                            AddPoint(mapPoint);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Trace.WriteLine(ex.Message);
            }
        }

        /// <summary>
        /// 加载环境设置对象。
        /// </summary>
        public void Load()
        {
            try
            {
                // 设置网络分析基本环境，这一步骤需要设置分析权重、节点、弧段标识字段、容限
                TransportationAnalystSetting setting = new TransportationAnalystSetting();
                setting.NetworkDataset = m_datasetLine;
                setting.EdgeIDField = m_edgeID;
                setting.NodeIDField = m_nodeID;
                setting.EdgeNameField = "roadName";
                setting.Tolerance = 89;

                WeightFieldInfos weightFieldInfos = new WeightFieldInfos();
                WeightFieldInfo weightFieldInfo = new WeightFieldInfo();
                weightFieldInfo.FTWeightField = "smLength";
                weightFieldInfo.TFWeightField = "smLength";
                weightFieldInfo.Name = "length";
                weightFieldInfos.Add(weightFieldInfo);
                setting.WeightFieldInfos = weightFieldInfos;
                setting.FNodeIDField = "SmFNode";
                setting.TNodeIDField = "SmTNode";

                //构造交通网络分析对象，加载环境设置对象
                m_analyst = new TransportationAnalyst();
                m_analyst.AnalystSetting = setting;
                m_analyst.Load();
            }
            catch (Exception e)
            {
                Trace.WriteLine(e.Message);
            }
        }

        /// <summary>
        /// 进行最短路径分析。
        /// </summary>
        /// <returns></returns>
        public bool Analyst()
        {
            try
            {
                m_count = 0;
                TransportationAnalystParameter parameter = new TransportationAnalystParameter();

                //设置障碍点及障碍边
                int[] barrierEdges = new int[m_barrierEdges.Count];
                for (int i = 0; i < barrierEdges.Length; i++)
                {
                    barrierEdges[i] = m_barrierEdges[i];
                }
                parameter.BarrierEdges = barrierEdges;

                int[] barrierNodes = new int[m_barrierNodes.Count];
                for (int i = 0; i < barrierNodes.Length; i++)
                {
                    barrierNodes[i] = m_barrierNodes[i];
                }
                parameter.BarrierNodes = barrierNodes;
                parameter.WeightName = "length";

                //设置最佳路径分析的返回对象
                parameter.Points = m_Points;
                parameter.IsNodesReturn = true;
                parameter.IsEdgesReturn = true;
                parameter.IsPathGuidesReturn = true;
                parameter.IsRoutesReturn = true;

                //进行分析并显示结果
                m_result = m_analyst.FindPath(parameter, false);
                if (m_result == null)
                {
                    MessageBox.Show("分析失败");
                    return false;
                }
                ShowResult();
                FillDataGridView(0);
                m_selectMode = SelectMode.None;
                return true;
            }
            catch (Exception e)
            {
                Trace.WriteLine(e.Message);
                return false;
            }
        }

        /// <summary>
        /// 显示结果。
        /// </summary>
        public void ShowResult()
        {
            try
            {
                //删除原有结果
                int count = m_trackingLayer.Count;
                for (int i = 0; i < count; i++)
                {
                    int index = m_trackingLayer.IndexOf("result");
                    if (index != -1)
                    {
                        m_trackingLayer.Remove(index);
                    }
                }
                FillDataGridView(0);
                for (int i = 0; i < m_result.Routes.Length; i++)
                {
                    GeoLineM geoLineM = m_result.Routes[0];
                    m_style.LineColor = Color.Blue;
                    m_style.LineWidth = 1;
                    geoLineM.Style = m_style;
                    m_trackingLayer.Add(geoLineM, "result");
                }
                m_mapControl.Map.RefreshTrackingLayer();

            }
            catch (Exception e)
            {
                Trace.WriteLine(e.Message);
            }
        }

        /// <summary>
        /// 填充DataGridView。
        /// </summary>
        /// <param name="pathNum"></param>
        public void FillDataGridView(Int32 pathNum)
        {
            try
            {
                //清除原数据，添加初始点信息
                m_dataGridView.Rows.Clear();
                Object[] objs = new Object[4];
                objs[0] = m_dataGridView.RowCount;
                objs[1] = "从起始点出发";
                objs[2] = "--";
                objs[3] = "--";
                m_dataGridView.Rows.Add(objs);

                //得到行驶导引对象，根据导引子项类型的不同进行不同的填充
                PathGuide[] pathGuides = m_result.PathGuides;
                PathGuide pathGuide = pathGuides[pathNum];

                for (int j = 1; j < pathGuide.Count; j++)
                {
                    PathGuideItem item = pathGuide[j];
                    objs[0] = m_dataGridView.RowCount;

                    //导引子项为站点的添加方式
                    if (item.IsStop)
                    {
                        String side = "无";
                        if (item.SideType == SideType.Left)
                            side = "左侧";
                        if (item.SideType == SideType.Right)
                            side = "右侧";
                        if (item.SideType == SideType.Middle)
                            side = "道路上";
                        String dis = item.Distance.ToString();
                        if (item.Index == -1 && item.ID == -1)
                        {
                            continue;
                        }
                        if (j != pathGuide.Count - 1)
                        {
                            objs[1] = "到达[" + item.Index + "号路由点],在道路" + side
                                    + dis;
                        }
                        else
                        {
                            objs[1] = "到达终点,在道路" + side + dis;
                        }
                        objs[2] = "";
                        objs[3] = "";
                        m_dataGridView.Rows.Add(objs);
                    }

                    //导引子项为弧段的添加方式
                    if (item.IsEdge)
                    {
                        String direct = "直行";
                        if (item.DirectionType == DirectionType.East)
                            direct = "东";
                        if (item.DirectionType == DirectionType.West)
                            direct = "西";
                        if (item.DirectionType == DirectionType.South)
                            direct = "南";
                        if (item.DirectionType == DirectionType.North)
                            direct = "北";

                        String weight = item.Weight.ToString();
                        String roadName = item.Name;
                        if (weight.Equals("0") && roadName.Equals(""))
                        {
                            objs[1] = "朝" + direct + "行走" + item.Length;
                            objs[2] = weight;
                            objs[3] = item.Length;
                            m_dataGridView.Rows.Add(objs);
                        }
                        else
                        {
                            String roadString = roadName.Equals("") ? "匿名路段" : roadName;
                            objs[1] = "沿着[" + roadString + "],朝" + direct + "行走"
                                    + item.Length;
                            objs[2] = weight;
                            objs[3] = item.Length;
                            m_dataGridView.Rows.Add(objs);
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Trace.WriteLine(e.Message);
            }
        }

        /// <summary>
        /// 添加分析经过点。
        /// </summary>
        public void AddPoint(Point2D mapPoint)
        {
            try
            {
                //在跟踪图层上添加点
                m_Points.Add(mapPoint);
                GeoPoint geoPoint = new GeoPoint(mapPoint);
                m_style.LineColor = Color.Green;
                m_style.MarkerSize = new Size2D(8, 8);
                geoPoint.Style = m_style;
                m_trackingLayer.Add(geoPoint, "Point");

                //在跟踪图层上添加文本对象
                TextPart part = new TextPart();
                part.X = geoPoint.X;
                part.Y = geoPoint.Y;
                part.Text = m_flag.ToString();
                m_flag++;
                GeoText geoText = new GeoText(part);
                m_trackingLayer.Add(geoText, "Point");
                m_mapControl.Map.RefreshTrackingLayer();
            }
            catch (Exception ex)
            {
                Trace.WriteLine(ex.Message);
            }
        }

        /// <summary>
        /// 对象选择事件。
        /// </summary>
        public void m_mapControl_GeometrySelected(Object sender, SuperMap.UI.GeometrySelectedEventArgs e)
        {
            if (m_selectMode != SelectMode.SelectBarrier)
                return;
            Selection selection = m_layerPoint.Selection;
            if (selection.Count <= 0)
            {
                selection = m_layerLine.Selection;
            }
            m_style.LineColor = Color.Red;
            m_style.MarkerSize = new Size2D(6, 6);
            m_style.LineWidth = 0.5;
            Recordset recordset = selection.ToRecordset();
            try
            {
                Geometry geometry = recordset.GetGeometry();

                //捕捉到点时，将捕捉到的点添加到障碍点列表中
                if (geometry.Type == GeometryType.GeoPoint)
                {
                    GeoPoint geoPoint = (GeoPoint)geometry;
                    int id = recordset.GetID();
                    m_barrierNodes.Add(id);

                    geoPoint.Style = m_style;
                    m_trackingLayer.Add(geoPoint, "barrierNode");
                }

                //捕捉到线时，将线对象添加到障碍线列表中
                if (geometry.Type == GeometryType.GeoLine)
                {
                    GeoLine geoLine = (GeoLine)geometry;
                    int id = recordset.GetID();
                    m_barrierEdges.Add(id);

                    geoLine.Style = m_style;
                    m_trackingLayer.Add(geoLine, "barrierEdge");
                }
                m_mapControl.Map.Refresh();
            }
            catch (Exception ex)
            {
                Trace.WriteLine(ex.Message);
            }
            finally
            {
                recordset.Dispose();
            }
        }

        /// <summary>
        /// 开始导引。
        /// </summary>
        public void Play()
        {
            m_timer.Start();
        }

        /// <summary>
        /// 停止导引。
        /// </summary>
        public void Stop()
        {
            m_timer.Stop();
        }

        /// <summary>
        /// 清除分析结果。
        /// </summary>
        public void Clear()
        {
            try
            {
                if (m_timer != null)
                    m_timer.Stop();
                m_flag = 1;
                m_Points = new Point2Ds();
                m_barrierNodes = new List<Int32>();
                m_barrierEdges = new List<Int32>();
                m_mapControl.Map.Layers[0].Selection.Clear();
                m_mapControl.Map.Layers[1].Selection.Clear();
                m_mapControl.Map.TrackingLayer.Clear();
                m_mapControl.Map.Refresh();
            }
            catch (Exception ex)
            {
                Trace.WriteLine(ex.Message);
            }
        }

        /// <summary>
        /// 设置选择模式
        /// </summary>
        /// <param name="mode"></param>
        public void SetSelectMode(SelectMode mode, Boolean canSelectLine)
        {
            m_selectMode = mode;
            m_layerLine.IsSelectable = canSelectLine;
        }

        /// <summary>
        /// 进行行驶导引。
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void m_timer_Tick(object sender, EventArgs e)
        {
            try
            {
                int index = m_trackingLayer.IndexOf("playPoint");
                if (index != -1)
                {
                    m_trackingLayer.Remove(index);
                }

                GeoLineM lineM = m_result.Routes[0];
                PointM pointM = lineM.GetPart(0)[m_count];

                //构造模拟对象
                GeoPoint point = new GeoPoint(pointM.X, pointM.Y);
                GeoStyle style = new GeoStyle();
                style.LineColor = Color.Red;
                style.MarkerSize = new Size2D(5, 5);
                point.Style = style;
                m_trackingLayer.Add(point, "playPoint");

                //跟踪对象
                m_count++;
                if (m_count >= lineM.GetPart(0).Count)
                {
                    m_count = 0;
                }
                m_mapControl.Map.RefreshTrackingLayer();
            }
            catch (Exception ex)
            {
                Trace.WriteLine(ex.Message);
            }
        }
    }
}
