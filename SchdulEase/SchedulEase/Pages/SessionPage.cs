namespace SchedulEase.Pages;

/// <summary>Teacher only: start a class session (occupy a room) or clock out of the current one.</summary>
public class SessionPage : Panel
{
    /// <summary>Set by RoomsPage so the clicked room is already selected here.</summary>
    public static object PendingRoomId;

    public SessionPage(PortalShell shell)
    {
        BackColor = Theme.Canvas;
        var body = new ScrollBody { Dock = DockStyle.Fill };
        Controls.Add(body);
        var c = body.Content;
        var teacher = shell.User;
        int y = 18;

        Ui.Text(c, "Class Session", Theme.Pad, y, Theme.CardW, 28, 20, Theme.TextPrimary, true);
        y += 28;
        Ui.Text(c, "Enter your class code, then pick a room to occupy.", Theme.Pad, y, Theme.CardW, 18, 12.5f, Theme.TextSecondary);
        y += 32;

        var mine = Campus.SessionOfTeacher(teacher.Id);
        if (mine != null)
        {
            PendingRoomId = null;
            Ui.Section(c, "Active Session", "Now", ref y);
            var card = new ActiveSessionCard(mine, () =>
            {
                Campus.EndSession(teacher.Id);
                shell.Toast("Session ended. The room is available again.");
                shell.Navigate(PortalPage.Session);
            }) { Location = new Point(Theme.Pad, y) };
            c.Controls.Add(card);
            y += card.Height + 6;
            Ui.Text(c, "Clock out to start another session.", Theme.Pad, y, Theme.CardW, 18, 12, Theme.TextSecondary);
            y += 30;
        }
        else
        {
            y = BuildForm(shell, c, y);
        }
        body.SetContentHeight(y + 20);
    }

    int BuildForm(PortalShell shell, Control c, int y)
    {
        Ui.Section(c, "Start Class Session", "Occupy room", ref y);

        var card = new RoundedPanel { Location = new Point(Theme.Pad, y), Width = Theme.CardW, Shadow = true, Border = Theme.BorderLight };
        const int ix = 14, iw = Theme.CardW - 28;
        int iy = 16;

        // 1) Class code -> duration is set automatically
        var code = Ui.LabeledField(card, "Class Code", "", ix, ref iy, iw, "e.g. 1818");

        var info = new Label
        {
            Location = new Point(ix, iy),
            Size = new Size(iw, 20),
            Font = Theme.F(12f, true),
            ForeColor = Theme.TextSecondary,
            BackColor = Color.Transparent,
            Text = "Enter the class code to set the duration."
        };
        card.Controls.Add(info);
        iy += 28;

        void UpdateDuration()
        {
            string text = code.Box.Text.Trim();
            var found = CourseCodes.Find(text);
            if (text.Length == 0)
            {
                info.Text = "Enter the class code to set the duration.";
                info.ForeColor = Theme.TextSecondary;
            }
            else if (found == null)
            {
                info.Text = "Code not found.";
                info.ForeColor = Color.FromArgb(185, 28, 28);
            }
            else
            {
                info.Text = $"Duration: {CourseCodes.Format(found.Minutes)}  -  {(found.IsMajor ? "Major subject" : "Minor subject")}";
                info.ForeColor = Color.FromArgb(21, 128, 61);
            }
        }
        code.Box.TextChanged += (_, _) => UpdateDuration();

        // 2) Subject and section are typed by the teacher
        var subject = Ui.LabeledField(card, "Subject", "", ix, ref iy, iw, "e.g. Object-Oriented Programming");
        var section = Ui.LabeledField(card, "Section", "", ix, ref iy, iw, "e.g. BSCS-3A");

        // 3) Room picker (available rooms only). Preselected if it came from the Rooms page.
        Ui.Text(card, "Room", ix, iy, iw, 16, 12, Theme.TextPrimary, true);
        var available = Campus.Rooms.Where(r => r.Status == RoomStatus.Available).OrderBy(r => r.BuildingId).ToList();
        var roomPicker = FieldBox.Dropdown();
        foreach (var r in available)
            roomPicker.Combo.Items.Add($"{Campus.FindBuilding(r.BuildingId).Title} · {r.Name}  ({r.Capacity} seats)");

        int selected = available.FindIndex(r => object.Equals(PendingRoomId, r.Id));
        PendingRoomId = null;
        if (available.Count > 0) roomPicker.Combo.SelectedIndex = selected >= 0 ? selected : 0;

        Ui.Field(card, roomPicker, ix, iy + 22, iw);
        iy += 70;

        void Occupy()
        {
            var found = CourseCodes.Find(code.Box.Text);
            if (found == null) { shell.Toast("Enter a valid class code first."); return; }
            if (string.IsNullOrWhiteSpace(subject.Box.Text)) { shell.Toast("Please enter the subject."); return; }
            if (string.IsNullOrWhiteSpace(section.Box.Text)) { shell.Toast("Please enter the section."); return; }
            if (roomPicker.Combo.SelectedIndex < 0) { shell.Toast("No available room to occupy."); return; }

            var room = available[roomPicker.Combo.SelectedIndex];

            // confirmation before occupying
            var answer = MessageBox.Show(
                $"Occupy {room.Name} for {CourseCodes.Format(found.Minutes)}?\n\n{found.Code} - {subject.Box.Text.Trim()} ({section.Box.Text.Trim()})",
                "Confirm occupy", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes) return;

            string error = Campus.StartSession(shell.User, code.Box.Text.Trim(), subject.Box.Text, section.Box.Text,
                                               found.Minutes, room.Id);
            if (error != null) { shell.Toast(error); return; }
            shell.Toast("Room occupied. Your session is now live.");
            shell.Navigate(PortalPage.Session);
        }

        var go = Ui.Btn(card, "Occupy Room", ix, iy, iw, 46, BtnLook.Gradient, Occupy, 16, 13.5f);
        go.Enabled = available.Count > 0;
        iy += 46 + 14;

        card.Height = iy + 5;
        c.Controls.Add(card);
        return y + card.Height + 12;
    }
}
