using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace NDispWin
{
    public partial class frm_DispCore_DispSetup_Brush : Form
    {
        string ParamPrefix = "Brush";

        public frm_DispCore_DispSetup_Brush()
        {
            InitializeComponent();
            GControl.LogForm(this);
        }

        private void btn_Jog_Click(object sender, EventArgs e)
        {
            frmJogGantry frm_Jog2 = new frmJogGantry();
            frm_Jog2.TopMost = true;
            frm_Jog2.Show();

            this.Left = 10;
            this.Top = 25;
            frm_Jog2.Left = this.Right;
            frm_Jog2.Top = this.Top;
        }

        private void frm_DispCore_DispSetup_Brush_Load(object sender, EventArgs e)
        {
            GControl.UpdateFormControl(this);
            this.Text = ParamPrefix + " Setup";

            btn_BrushB.Visible = GDefine.GantryConfig == GDefine.EGantryConfig.XY_ZX2Y2_Z2;

            UpdateDisplay();
        }
        private void frm_DispCore_DispSetup_Brush_FormClosed(object sender, FormClosedEventArgs e)
        {
            TaskDisp.Brush.SaveSetup();
        }

        private void UpdateDisplay()
        {
            lbl_LineStartX.Text = TaskDisp.Brush.LineStart.X.ToString("f3");
            lbl_LineStartY.Text = TaskDisp.Brush.LineStart.Y.ToString("f3");
            lbl_Pass1X.Text = TaskDisp.Brush.Pass[0].X.ToString("f3");
            lbl_Pass1Y.Text = TaskDisp.Brush.Pass[0].Y.ToString("f3");
            lbl_Pass2X.Text = TaskDisp.Brush.Pass[1].X.ToString("f3");
            lbl_Pass2Y.Text = TaskDisp.Brush.Pass[1].Y.ToString("f3");
            lbl_Pass3X.Text = TaskDisp.Brush.Pass[2].X.ToString("f3");
            lbl_Pass3Y.Text = TaskDisp.Brush.Pass[2].Y.ToString("f3");
            lbl_LineEndX.Text = TaskDisp.Brush.LineEnd.X.ToString("f3");
            lbl_LineEndY.Text = TaskDisp.Brush.LineEnd.Y.ToString("f3");

            lbl_BrushHeightOffset.Text = TaskDisp.Brush.BrushHeightOffset.ToString();
            lbl_Depth.Text = TaskDisp.Brush.Depth.ToString();
            lbl_LiftHeight.Text = TaskDisp.Brush.LiftHeight.ToString();
            lbl_Speed.Text = TaskDisp.Brush.Speed.ToString();
            lbl_Accel.Text = TaskDisp.Brush.Accel.ToString();
            lbl_Count.Text = TaskDisp.Brush.Count.ToString();
        }

        private void btn_Close_Click(object sender, EventArgs e)
        {
            try
            {
                TaskDisp.TaskMoveGZZ2Up();
            }
            catch { };
            Close();
        }

        private void GotoXY(TPos3 Pos)
        {
            if (Pos.X == 0 && Pos.Y == 0) return;//not setup

            if (!TaskDisp.TaskMoveGZZ2Up()) return;
            if (!TaskGantry.SetMotionParamGXY()) return;
            if (!TaskGantry.MoveAbsGXY(Pos.X, Pos.Y)) return;
        }
        private TPos3 SetXY(TPos3 Pos, string Name)//return current GXY, log old and new
        {
            NSW.Net.Point2D Old = new NSW.Net.Point2D(Pos.X, Pos.Y);
            TPos3 NewPos = new TPos3(TaskGantry.GXPos(), TaskGantry.GYPos(), 0);

            NSW.Net.Point2D New = new NSW.Net.Point2D(NewPos.X, NewPos.Y);
            Log.OnAction("Set", ParamPrefix + ", " + Name, Old, New);
            return NewPos;
        }
        private void ClearPass(int i)
        {
            TaskDisp.Brush.Pass[i] = new TPos3(0, 0, 0);
            Log.OnAction("Clear", ParamPrefix + ", Pass " + (i + 1).ToString());
            UpdateDisplay();
        }

        private void btn_LineStart_Click(object sender, EventArgs e)
        {
            GotoXY(TaskDisp.Brush.LineStart);
        }
        private void btn_SetLineStart_Click(object sender, EventArgs e)
        {
            TaskDisp.Brush.LineStart = SetXY(TaskDisp.Brush.LineStart, "Line Start");
            UpdateDisplay();
        }
        private void lbl_LineStartX_Click(object sender, EventArgs e)
        {
            UC.AdjustExec(ParamPrefix + ", Line Start X", ref TaskDisp.Brush.LineStart.X, -1000, 1000);
            UpdateDisplay();
        }
        private void lbl_LineStartY_Click(object sender, EventArgs e)
        {
            UC.AdjustExec(ParamPrefix + ", Line Start Y", ref TaskDisp.Brush.LineStart.Y, -1000, 1000);
            UpdateDisplay();
        }

        private void btn_Pass1_Click(object sender, EventArgs e)
        {
            GotoXY(TaskDisp.Brush.Pass[0]);
        }
        private void btn_SetPass1_Click(object sender, EventArgs e)
        {
            TaskDisp.Brush.Pass[0] = SetXY(TaskDisp.Brush.Pass[0], "Pass 1");
            UpdateDisplay();
        }
        private void btn_ClearPass1_Click(object sender, EventArgs e)
        {
            ClearPass(0);
        }
        private void lbl_Pass1X_Click(object sender, EventArgs e)
        {
            UC.AdjustExec(ParamPrefix + ", Pass 1 X", ref TaskDisp.Brush.Pass[0].X, -1000, 1000);
            UpdateDisplay();
        }
        private void lbl_Pass1Y_Click(object sender, EventArgs e)
        {
            UC.AdjustExec(ParamPrefix + ", Pass 1 Y", ref TaskDisp.Brush.Pass[0].Y, -1000, 1000);
            UpdateDisplay();
        }

        private void btn_Pass2_Click(object sender, EventArgs e)
        {
            GotoXY(TaskDisp.Brush.Pass[1]);
        }
        private void btn_SetPass2_Click(object sender, EventArgs e)
        {
            TaskDisp.Brush.Pass[1] = SetXY(TaskDisp.Brush.Pass[1], "Pass 2");
            UpdateDisplay();
        }
        private void btn_ClearPass2_Click(object sender, EventArgs e)
        {
            ClearPass(1);
        }
        private void lbl_Pass2X_Click(object sender, EventArgs e)
        {
            UC.AdjustExec(ParamPrefix + ", Pass 2 X", ref TaskDisp.Brush.Pass[1].X, -1000, 1000);
            UpdateDisplay();
        }
        private void lbl_Pass2Y_Click(object sender, EventArgs e)
        {
            UC.AdjustExec(ParamPrefix + ", Pass 2 Y", ref TaskDisp.Brush.Pass[1].Y, -1000, 1000);
            UpdateDisplay();
        }

        private void btn_Pass3_Click(object sender, EventArgs e)
        {
            GotoXY(TaskDisp.Brush.Pass[2]);
        }
        private void btn_SetPass3_Click(object sender, EventArgs e)
        {
            TaskDisp.Brush.Pass[2] = SetXY(TaskDisp.Brush.Pass[2], "Pass 3");
            UpdateDisplay();
        }
        private void btn_ClearPass3_Click(object sender, EventArgs e)
        {
            ClearPass(2);
        }
        private void lbl_Pass3X_Click(object sender, EventArgs e)
        {
            UC.AdjustExec(ParamPrefix + ", Pass 3 X", ref TaskDisp.Brush.Pass[2].X, -1000, 1000);
            UpdateDisplay();
        }
        private void lbl_Pass3Y_Click(object sender, EventArgs e)
        {
            UC.AdjustExec(ParamPrefix + ", Pass 3 Y", ref TaskDisp.Brush.Pass[2].Y, -1000, 1000);
            UpdateDisplay();
        }

        private void btn_LineEnd_Click(object sender, EventArgs e)
        {
            GotoXY(TaskDisp.Brush.LineEnd);
        }
        private void btn_SetLineEnd_Click(object sender, EventArgs e)
        {
            TaskDisp.Brush.LineEnd = SetXY(TaskDisp.Brush.LineEnd, "Line End");
            UpdateDisplay();
        }
        private void lbl_LineEndX_Click(object sender, EventArgs e)
        {
            UC.AdjustExec(ParamPrefix + ", Line End X", ref TaskDisp.Brush.LineEnd.X, -1000, 1000);
            UpdateDisplay();
        }
        private void lbl_LineEndY_Click(object sender, EventArgs e)
        {
            UC.AdjustExec(ParamPrefix + ", Line End Y", ref TaskDisp.Brush.LineEnd.Y, -1000, 1000);
            UpdateDisplay();
        }

        private void lbl_BrushHeightOffset_Click(object sender, EventArgs e)
        {
            UC.AdjustExec(ParamPrefix + ", Brush Height Offset", ref TaskDisp.Brush.BrushHeightOffset, -10, 50);
            UpdateDisplay();
        }
        private void lbl_Depth_Click(object sender, EventArgs e)
        {
            UC.AdjustExec(ParamPrefix + ", Depth", ref TaskDisp.Brush.Depth, 0, 5);
            UpdateDisplay();
        }
        private void lbl_LiftHeight_Click(object sender, EventArgs e)
        {
            UC.AdjustExec(ParamPrefix + ", Lift Height", ref TaskDisp.Brush.LiftHeight, 0.5, 20);
            UpdateDisplay();
        }
        private void lbl_Speed_Click(object sender, EventArgs e)
        {
            UC.AdjustExec(ParamPrefix + ", Speed", ref TaskDisp.Brush.Speed, 0.1, 200);
            UpdateDisplay();
        }
        private void lbl_Accel_Click(object sender, EventArgs e)
        {
            UC.AdjustExec(ParamPrefix + ", Accel", ref TaskDisp.Brush.Accel, 10, 5000);
            UpdateDisplay();
        }
        private void lbl_Count_Click(object sender, EventArgs e)
        {
            UC.AdjustExec(ParamPrefix + ", Count", ref TaskDisp.Brush.Count, 1, 50);
            UpdateDisplay();
        }

        private void btn_BrushA_Click(object sender, EventArgs e)
        {
            TaskDisp.Brush.Execute(true, false);
            UpdateDisplay();
        }
        private void btn_BrushB_Click(object sender, EventArgs e)
        {
            TaskDisp.Brush.Execute(false, true);
            UpdateDisplay();
        }
    }
}
