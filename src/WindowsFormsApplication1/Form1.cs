using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using SuperMap.Data;
using SuperMap.Mapping;
using System.Diagnostics;
using SuperMap.UI;

namespace WindowsFormsApplication1
{
    public partial class Form1 : Form
    {
        int P = 0;
        string m_numThemeLayerName = null;
        public enum MeasureAction
        {
            None,
            Distance,
            Area
        }
        private MeasureAction m_myAction;
        //定义存储字符串的变量
        private readonly String m_meter = "米";
        private readonly String m_squareMeter = "平方米";
        private readonly String m_length = "总长度：";
        private readonly String m_lengthcurrent = "当前长度:";
        private readonly String m_area = "面积：";
        private Layer m_pointLayer;
        private Layer m_lineLayer;
        private Layer m_regionLayer;
        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            

        }

        /// <summary>
        /// 在跟踪绘制结束事件中根据选择显示最后结果
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void TrackedHandler(object sender, TrackedEventArgs e)
        {
            try
            {
                switch (m_myAction)
                {
                    case MeasureAction.Distance:
                        {
                            String totalLength = String.Format("{0}{1}{2}", m_length, Math.Round(Convert.ToDecimal(e.Length), 2), m_meter);
                            MessageBox.Show(totalLength);
                        }
                        break;
                    case MeasureAction.Area:
                        {
                            String totalArea = String.Format("{0}{1}{2}", m_area, Math.Round(Convert.ToDecimal(e.Area), 2), m_squareMeter);
                            MessageBox.Show(totalArea);
                        }
                        break;
                    default:
                        break;
                }
            }
            catch (Exception ex)
            {
                Trace.WriteLine(ex.Message);
            }
        }

        private void toolStripButton1_Click(object sender, EventArgs e)
        {
            mapControl1.Action = SuperMap.UI.Action.Pan;
        }

        private void toolStripButton2_Click(object sender, EventArgs e)
        {
            mapControl1.Action = SuperMap.UI.Action.ZoomIn;
        }

        private void toolStripButton3_Click(object sender, EventArgs e)
        {
            mapControl1.Action = SuperMap.UI.Action.ZoomOut;
        }

        private void toolStripButton4_Click(object sender, EventArgs e)
        {
            mapControl1.Map.ViewEntire();
        }

        private void 空间查询ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            P = 1;
            mapControl1.Action = SuperMap.UI.Action.Select2;
        }

        private void button1_Click(object sender, EventArgs e)
        {
            string name = textBox2.Text; //名称

            if (P == 1 && name=="")
            {
                getAttributre();
                return;
            }

            if (name == "")
            {
                MessageBox.Show("查询内容为空，无法提供查询", "提示");
            }
            else
            {
                //定义图层个数
                Int32 layerCount = mapControl1.Map.Layers.Count;
                //判断当前地图窗口中是否有打开的图层
                if (layerCount == 0)
                {
                    MessageBox.Show("请先打开一个矢量数据集！");
                    return;
                }

                //定义查询条件信息;
                QueryParameter queryParameter = new QueryParameter();
                queryParameter.AttributeFilter = "NAME  like '%" + name + "%'";
                queryParameter.CursorType = CursorType.Static;

                //得到矢量数据集并强制转换为矢量数据集类型
                DatasetVector dataset = mapControl1.Map.Layers[0].Dataset as DatasetVector;


                //通过查询条件对矢量数据集进行查询,从数据集中查询出属性数据，
                Recordset recordset = dataset.Query(queryParameter);



                dataGridView1.Columns.Clear();
                dataGridView1.Rows.Clear();

                for (int i = 0; i < recordset.FieldCount; i++)
                {
                    //定义并获得字段名称
                    String fieldName = recordset.GetFieldInfos()[i].Name;

                    //将得到的字段名称添加到dataGridView列中
                    dataGridView1.Columns.Add(fieldName, fieldName);
                }

                //初始化row
                DataGridViewRow row = null;

                //根据选中记录的个数，将选中对象的信息添加到dataGridView中显示
                while (!recordset.IsEOF)
                {
                    row = new DataGridViewRow();
                    for (int i = 0; i < recordset.FieldCount; i++)
                    {
                        //定义并获得字段值
                        Object fieldValue = recordset.GetFieldValue(i);

                        //将字段值添加到dataGridView中对应的位置
                        DataGridViewTextBoxCell cell = new DataGridViewTextBoxCell();
                        if (fieldValue != null)
                        {
                            cell.ValueType = fieldValue.GetType();
                            cell.Value = fieldValue;
                        }

                        row.Cells.Add(cell);
                    }

                    dataGridView1.Rows.Add(row);

                    recordset.MoveNext();
                }
                dataGridView1.Update();

                Recordset recordsetw = dataset.Query(queryParameter);
                //判断是否有查询结果
                if (recordsetw.RecordCount > 0)
                {
                    HospitalForm hpf = new HospitalForm();

                    hpf.hname = recordsetw.GetFieldValue(10).ToString();

                    hpf.label1.Text = hpf.label1.Text + hpf.hname;
                    hpf.label2.Text = hpf.label2.Text + recordsetw.GetFieldValue(11).ToString();
                    hpf.label3.Text = hpf.label3.Text + recordsetw.GetFieldValue(12).ToString();
                    hpf.label4.Text = hpf.label4.Text + recordsetw.GetFieldValue(14).ToString();
                    hpf.label5.Text = hpf.label5.Text + recordsetw.GetFieldValue(15).ToString();
                    hpf.label6.Text = hpf.label6.Text + recordsetw.GetFieldValue(16).ToString();

                    string imgpath = System.Windows.Forms.Application.StartupPath + "\\医院图片\\" + hpf.hname+ ".jpg";
                    hpf.pictureBox1.Image = Image.FromFile(imgpath);
                    hpf.Show();

                    return;
                }

                //把查询得到的数据加入到选择集中(使其高亮显示)
                Selection select = mapControl1.Map.Layers[0].Selection;
                select.FromRecordset(recordset);
                recordset.Dispose();
                mapControl1.Refresh();
            }


        }


        private void getAttributre()
        {
            //获取选择集
            Selection[] selection = mapControl1.Map.FindSelection(true);

            //判断选择集是否为空
            if (selection == null || selection.Length == 0)
            {
                MessageBox.Show("请选择要查询属性的空间对象");
                return;
            }

            //将选择集转换为记录
            Recordset recordset = selection[0].ToRecordset();

            dataGridView1.Columns.Clear();
            dataGridView1.Rows.Clear();

            for (int i = 0; i < recordset.FieldCount; i++)
            {
                //定义并获得字段名称
                String fieldName = recordset.GetFieldInfos()[i].Name;

                //将得到的字段名称添加到dataGridView列中
                dataGridView1.Columns.Add(fieldName, fieldName);
            }

            //初始化row
            DataGridViewRow row = null;

            //根据选中记录的个数，将选中对象的信息添加到dataGridView中显示
            while (!recordset.IsEOF)
            {
                row = new DataGridViewRow();
                for (int i = 0; i < recordset.FieldCount; i++)
                {
                    //定义并获得字段值
                    Object fieldValue = recordset.GetFieldValue(i);

                    //将字段值添加到dataGridView中对应的位置
                    DataGridViewTextBoxCell cell = new DataGridViewTextBoxCell();
                    if (fieldValue != null)
                    {
                        cell.ValueType = fieldValue.GetType();
                        cell.Value = fieldValue;
                    }

                    row.Cells.Add(cell);
                }

                dataGridView1.Rows.Add(row);
                recordset.MoveNext();
            }
            dataGridView1.Update();

            recordset.Dispose();
        }

        private String m_themeLayerName;
        private Layer m_layer;
     


        public class LabelItem
        {
            Color m_color;
            String m_caption;

            public LabelItem(Color color, String caption)
            {
                m_color = color;
                m_caption = caption;
            }

            public Color Color
            {
                get { return m_color; }
            }

            public String Caption
            {
                get { return m_caption; }
            }
        }

      

        private void 地图输出ToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            try
            {
                String result = String.Empty;

                SaveFileDialog dialog = new SaveFileDialog();
                dialog.Title = "请选择要保存的文件路径";
                dialog.Filter = String.Format("{0}格式(*.{0})|*.{0}", "jpg");
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    result = dialog.FileName;
                }
                mapControl1.Map.OutputMapToJPG(result);
            }
            catch (Exception ex)
            {
                Trace.WriteLine(ex.Message);
            }
        }

        private void 长度测量ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DrawMeasure(MeasureAction.Distance);
        }

        /// <summary>
        /// 选择不同的绘制状态
        /// </summary>
        public void DrawMeasure(MeasureAction myAction)
        {
            m_myAction = myAction;

            switch (m_myAction)
            {
                case MeasureAction.Distance:
                    {
                        mapControl1.Action = SuperMap.UI.Action.CreatePolyline;
                    }
                    break;
                case MeasureAction.Area:
                    {
                        mapControl1.Action = SuperMap.UI.Action.CreatePolygon;
                    }
                    break;
                default:
                    break;
            }
        }

        private void 面积测量ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DrawMeasure(MeasureAction.Area);
        }

        private void 关闭测量ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DrawMeasure(MeasureAction.None);
            mapControl1.Action = SuperMap.UI.Action.Null;
        }

        private void button11_Click(object sender, EventArgs e)
        {
            Button btn = (Button)sender;
            string name = btn.Text;

            clearResultLayer();
            SQLMap("Department  like '%" + name + "%'", "医院@suzhou");

            mapControl1.Refresh();
        }

        private void button26_Click(object sender, EventArgs e)
        {
            Button btn = (Button)sender;
            string name = btn.Text;

            clearResultLayer();
            SQLMap("Grade  like '%" + name + "%'", "医院@suzhou");

            mapControl1.Refresh();
        }

        private void 打开工作空间ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            System.Windows.Forms.OpenFileDialog openFileDialog2;
            openFileDialog2 = new OpenFileDialog();
            openFileDialog2.Title = "空间空间";
            openFileDialog2.Filter = "空间空间 (*.smwu)|*.smwu";

            if (openFileDialog2.ShowDialog() == DialogResult.OK)
            {

                string sFilePath = openFileDialog2.FileName; ;

                //打开工作空间文件
                WorkspaceConnectionInfo connectionInfo = new WorkspaceConnectionInfo(sFilePath);
                //打开工作空间
                workspace1.Open(connectionInfo);

                //建立MapControl与Workspace的连接
                mapControl1.Map.Workspace = workspace1;
                //判断工作空间中是否有地图
                if (workspace1.Maps.Count == 0)
                {
                    MessageBox.Show("当前工作空间中不存在地图!");
                    return;
                }
                //通过名称打开工作空间中的地图
                mapControl1.Map.Open("map");
                mapControl1.TrackMode = TrackMode.Track;
                //刷新地图窗口
                mapControl1.Map.Refresh();
                layersControl1.Map = mapControl1.Map;

                mapControl1.Tracked += new TrackedEventHandler(TrackedHandler);
            }
        }

        private void clearResultLayer()
        {
            for (int i = 0; i < mapControl1.Map.Layers.Count; i++) {
                mapControl1.Map.Layers[i].Selection.Clear();
            }  
            mapControl1.Refresh();
        }

        private void SQLMap(string sql, string layername)
        {

            if (sql == "")
            {
                MessageBox.Show("查询内容为空，无法提供查询", "提示");
            }
            else
            {
                //定义图层个数
                Int32 layerCount = mapControl1.Map.Layers.Count;
                //判断当前地图窗口中是否有打开的图层
                if (layerCount == 0)
                {
                    MessageBox.Show("请先打开一个矢量数据集！");
                    return;
                }

                //定义查询条件信息;
                QueryParameter queryParameter = new QueryParameter();
                queryParameter.AttributeFilter = sql;
                queryParameter.CursorType = CursorType.Static;

                Layer layer = mapControl1.Map.Layers.FindLayer(layername);
                //得到矢量数据集并强制转换为矢量数据集类型
                DatasetVector dataset = layer.Dataset as DatasetVector;
                //通过查询条件对矢量数据集进行查询,从数据集中查询出属性数据，
                Recordset recordset = dataset.Query(queryParameter);

                dataGridView1.Columns.Clear();
                dataGridView1.Rows.Clear();

                for (int i = 0; i < recordset.FieldCount; i++)
                {
                    //定义并获得字段名称
                    String fieldName = recordset.GetFieldInfos()[i].Name;
                    //将得到的字段名称添加到dataGridView列中
                    dataGridView1.Columns.Add(fieldName, fieldName);
                }

                //初始化row
                DataGridViewRow row = null;

                //根据选中记录的个数，将选中对象的信息添加到dataGridView中显示
                while (!recordset.IsEOF)
                {
                    row = new DataGridViewRow();
                    for (int i = 0; i < recordset.FieldCount; i++)
                    {
                        //定义并获得字段值
                        Object fieldValue = recordset.GetFieldValue(i);

                        //将字段值添加到dataGridView中对应的位置
                        DataGridViewTextBoxCell cell = new DataGridViewTextBoxCell();
                        if (fieldValue != null)
                        {
                            cell.ValueType = fieldValue.GetType();
                            cell.Value = fieldValue;
                        }

                        row.Cells.Add(cell);
                    }

                    dataGridView1.Rows.Add(row);

                    recordset.MoveNext();
                }
                dataGridView1.Update();

                //把查询得到的数据加入到选择集中(使其高亮显示)
                Selection select = mapControl1.Map.Layers[1].Selection;
                select.FromRecordset(recordset);
                recordset.Dispose();

                mapControl1.Refresh();
            }
        }
        private path m_sampleRun;
        private Workspace m_workspace;
        private MapControl m_mapControl;
        private void tabControl1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (tabControl1.SelectedIndex == 1)
            {
                this.m_workspace = new SuperMap.Data.Workspace();
                this.m_mapControl = new SuperMap.UI.MapControl();

                m_mapControl.Dock = DockStyle.Fill;
                this.tabPage2.Controls.Add(m_mapControl);
                this.tabPage2.Controls.SetChildIndex(m_mapControl, 0);
                m_sampleRun = new path(m_workspace, m_mapControl);

                panel2.Visible = true;
            }
            else {

                panel2.Visible = false;
            }
        }

        private void button1_Click_1(object sender, EventArgs e)
        {
            m_sampleRun.SetSelectMode(path.SelectMode.SelectPoint, false);
        }

        private void button2_Click(object sender, EventArgs e)
        {
            m_sampleRun.Analyst();
        }

        private void button31_Click(object sender, EventArgs e)
        {
            try
            {
                m_sampleRun.Clear();

                path.SelectMode mode = path.SelectMode.SelectPoint;
                m_sampleRun.SetSelectMode(mode, false);


                mode = path.SelectMode.SelectBarrier;
                m_sampleRun.SetSelectMode(mode, true);
            }
            catch (Exception ex)
            {
                Trace.WriteLine(ex.Message);
            }
        }

        private void 查看数据ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            //获取选择集
            Selection[] selection = mapControl1.Map.FindSelection(true);

            //判断选择集是否为空
            if (selection == null || selection.Length == 0)
            {
                MessageBox.Show("请选择要查询属性的空间对象");
                return;
            }

            //将选择集转换为记录
            Recordset recordset = selection[0].ToRecordset();

           dataGridView1.Columns.Clear();
           dataGridView1.Rows.Clear();

            for (int i = 0; i < recordset.FieldCount; i++)
            {
                //定义并获得字段名称
                String fieldName = recordset.GetFieldInfos()[i].Name;

                //将得到的字段名称添加到dataGridView列中
               dataGridView1.Columns.Add(fieldName, fieldName);
            }

            //初始化row
            DataGridViewRow row = null;

            //根据选中记录的个数，将选中对象的信息添加到dataGridView中显示
            while (!recordset.IsEOF)
            {
                row = new DataGridViewRow();
                for (int i = 0; i < recordset.FieldCount; i++)
                {
                    //定义并获得字段值
                    Object fieldValue = recordset.GetFieldValue(i);

                    //将字段值添加到dataGridView中对应的位置
                    DataGridViewTextBoxCell cell = new DataGridViewTextBoxCell();
                    if (fieldValue != null)
                    {
                        cell.ValueType = fieldValue.GetType();
                        cell.Value = fieldValue;
                    }

                    row.Cells.Add(cell);
                }

               dataGridView1.Rows.Add(row);

                recordset.MoveNext();
            }
           dataGridView1.Update();
        }

        private void 清除选中ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            clearResultLayer();
        }

        private void 插值专题图ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            mapControl1.Map.Open("czmap");
            mapControl1.TrackMode = TrackMode.Track;
            //刷新地图窗口
            mapControl1.Map.Refresh();
            layersControl1.Map = mapControl1.Map;
        }

        private void 道路标签专题ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            CheckUniformStyleThemeLabelDisplay(true);
        }

        /// <summary>
        /// 通过属性m_isThemeLayerDisplay来控制是否显示统一风格标签专题图
        /// </summary>
        public void CheckUniformStyleThemeLabelDisplay(Boolean m_isThemeLayerDisplay)
        {
            try
            {
                if (m_isThemeLayerDisplay)
                {
                    AddUniformStyleThemeLabelLayer();
                }
                else
                {
                    mapControl1.Map.Layers.Remove(m_themeLayerName);
                    mapControl1.Map.Refresh();
                }
            }
            catch (Exception ex)
            {
                Trace.WriteLine(ex.Message);
            }
        }
        private DatasetVector m_dataset;
        /// <summary>
        /// 设置专题图的属性，添加专题图图层到地图
        /// </summary>
        private void AddUniformStyleThemeLabelLayer()
        {
            try
            {
                m_dataset = workspace1.Datasources[0].Datasets["road"] as DatasetVector;
                ThemeLabel themeLabel = new ThemeLabel();
                TextStyle textStyle = new TextStyle();
                textStyle.ForeColor = Color.FromArgb(115, 0, 74);
                textStyle.BackColor = Color.FromArgb(231, 227, 231);
                textStyle.Bold = true;
                textStyle.Outline = true;
                textStyle.FontHeight = 2;
                themeLabel.LabelExpression = "NAME_1";
                //设置统一风格
                themeLabel.UniformStyle = textStyle;
                //将制作好的专题图添加到地图中显示
                Layer themeLayer = mapControl1.Map.Layers.Add(m_dataset, themeLabel, true);
                m_themeLayerName = themeLayer.Name;

                mapControl1.Map.Refresh();
            }
            catch (Exception ex)
            {
                Trace.WriteLine(ex.Message);
            }
        }
        private void ThemeDisplayOfPop()
        {
            try
            {
                m_dataset = workspace1.Datasources[0].Datasets["医院"] as DatasetVector;
                ThemeGraduatedSymbol themeGraduatedSymbol = new ThemeGraduatedSymbol();
                themeGraduatedSymbol.Expression = "S_ID";

                themeGraduatedSymbol.BaseValue = 1;
                themeGraduatedSymbol.GraduatedMode = GraduatedMode.SquareRoot;
                themeGraduatedSymbol.IsFlowEnabled = true; //false

                GeoStyle geoStyle = themeGraduatedSymbol.PositiveStyle;
                geoStyle.LineColor = Color.Pink;
                Layer themeLayer = mapControl1.Map.Layers.Add(m_dataset, themeGraduatedSymbol, true);
                m_themeLayerName = themeLayer.Name;


                mapControl1.Map.Refresh();
            }
            catch (Exception)
            {
            }
        }
        private void timer1_Tick(object sender, EventArgs e)
        {
            this.Timer123.Text = DateTime.Now.ToString();
        }

        private void 医疗密集程度专题ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (m_numThemeLayerName == null)
            {
                ThemeDisplayOfPop();
            }
            else
            {
                this.m_mapControl.Map.Layers.Remove(m_numThemeLayerName);
                this.m_mapControl.Map.Refresh();
                m_numThemeLayerName = null;
            }
        }
    }
}
