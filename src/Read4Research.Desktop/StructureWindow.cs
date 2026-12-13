using System.Windows;
using System.Windows.Controls;
using System.Text.Json.Nodes;
using Read4Research.Core;

namespace Read4Research.Desktop;

public sealed class StructureWindow : Window
{
    readonly MainWindow main;
    readonly StackPanel body = new() { Margin = new Thickness(28) };
    public StructureWindow(MainWindow owner)
    {
        Owner=main=owner; Title="Section / Subsection 관리 · Read4Research";
        Width=720; Height=720; WindowStartupLocation=WindowStartupLocation.CenterOwner;
        Style=(Style)Application.Current.FindResource(typeof(Window)); Content=Ui.Scroll(body); Render();
    }
    void Render()
    {
        var library=main.Store.Read();body.Children.Clear();
        body.Children.Add(Ui.Text("Section / Subsection",26,bold:true));
        body.Children.Add(Ui.Text("Section으로 큰 주제를 나누고, 그 아래 Subsection에 논문을 배치하세요.",14,"#86868B"));
        body.Children.Add(Ui.Button("+ Section 추가",()=>EditChapter(null),true));
        if(library.Chapters.Count==0)body.Children.Add(Ui.Text("아직 분류가 없습니다. 원하는 이름으로 첫 Section을 만들어 보세요.",14,"#86868B"));
        foreach(var c in library.OrderedChapters)
        {
            var group=new StackPanel();group.Children.Add(Ui.Text(c.S("title"),19,bold:true));
            var actions=Ui.Row();actions.Children.Add(Ui.Button("이름 변경",()=>EditChapter(c)));
            actions.Children.Add(Ui.Button("+ Subsection 추가",()=>EditSection(null,c.S("id"))));group.Children.Add(actions);
            var children=library.Sections.Values.Where(s=>s.S("chapter")==c.S("id")).OrderBy(s=>s.N("rank")).ToList();
            if(children.Count==0)group.Children.Add(Ui.Text("Subsection을 추가하면 보드에 논문을 배치할 수 있습니다.",13,"#86868B"));
            foreach(var s in children)
            {
                var line=new DockPanel{Margin=new Thickness(14,6,0,0)};
                var edit=Ui.Button("수정",()=>EditSection(s,c.S("id")));DockPanel.SetDock(edit,Dock.Right);line.Children.Add(edit);
                line.Children.Add(Ui.Text(s.S("title")+$"  ·  {library.Members(s.S("id")).Count}편",14));group.Children.Add(line);
            }
            body.Children.Add(Ui.Panel(group));
        }
    }
    void EditChapter(JsonObject? chapter)
    {
        var dialog=new Window{Owner=this,Title=chapter==null?"Section 추가":"Section 이름 변경",Width=480,Height=250,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var panel=new StackPanel{Margin=new Thickness(24)};dialog.Content=panel;var title=Ui.Field(panel,"Section 이름",chapter?.S("title")??"");
        panel.Children.Add(Ui.Button("저장",()=>{
            if(chapter==null)main.Store.AddChapter(title.Text);
            else main.Store.Append("chapter.patch",new(){["id"]=chapter.S("id"),["patch"]=new JsonObject{["title"]=title.Text.Trim()}});
            dialog.Close();main.Refresh(true);Render();
        },true));dialog.ShowDialog();
    }
    void EditSection(JsonObject? section,string parent)
    {
        var chapters=main.Store.Read().OrderedChapters.ToArray();
        var dialog=new Window{Owner=this,Title=section==null?"Subsection 추가":"Subsection 수정",Width=500,Height=340,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var panel=new StackPanel{Margin=new Thickness(24)};dialog.Content=panel;
        panel.Children.Add(Ui.Text("상위 Section",13,"#86868B"));var choice=Ui.Choice(chapters.Select(c=>c.S("title")),Array.FindIndex(chapters,c=>c.S("id")==parent));panel.Children.Add(choice);
        var title=Ui.Field(panel,"Subsection 이름",section?.S("title")??"");
        panel.Children.Add(Ui.Button("저장",()=>{
            var selected=chapters[choice.SelectedIndex].S("id");
            if(section==null)main.Store.AddSection(selected,title.Text);
            else main.Store.Append("section.patch",new(){["id"]=section.S("id"),["patch"]=new JsonObject{["title"]=title.Text.Trim(),["chapter"]=selected}});
            dialog.Close();main.Refresh(true);Render();
        },true));dialog.ShowDialog();
    }
}
