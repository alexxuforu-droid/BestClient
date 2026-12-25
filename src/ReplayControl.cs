using System;
using System.ComponentModel;
using System.Windows.Input;
namespace Hopline {
 internal enum ReplayPhase {Off,Buffering,Ready,Saving}
 internal sealed class ReplayControl:ICommand,INotifyPropertyChanged {
  readonly Action persist;
  public ReplayControl(Action save){persist=save;}
  public ReplayPhase Phase{get;private set;}
  public string Caption{get{
   switch(Phase){
    case ReplayPhase.Buffering:return "Buffering";
    case ReplayPhase.Saving:return "Saving…";
    default:return "Save clip";
   }
  }}
  public event PropertyChangedEventHandler PropertyChanged;
  public event EventHandler CanExecuteChanged;
  void Set(ReplayPhase next){
   if(next==Phase)return;
   Phase=next;
   if(PropertyChanged!=null)PropertyChanged(this,new PropertyChangedEventArgs("Caption"));
   if(CanExecuteChanged!=null)CanExecuteChanged(this,EventArgs.Empty);
  }
  public void Start(){if(Phase==ReplayPhase.Off)Set(ReplayPhase.Buffering);}
  public void Segment(){if(Phase==ReplayPhase.Buffering)Set(ReplayPhase.Ready);}
  public void Stop(){Set(ReplayPhase.Off);}
  public void Finish(){if(Phase==ReplayPhase.Saving)Set(ReplayPhase.Ready);}
  public bool CanExecute(object parameter){return Phase==ReplayPhase.Ready;}
  public void Execute(object parameter){
   if(!CanExecute(parameter))return;
   Set(ReplayPhase.Saving);
   try{persist();}catch{Finish();throw;}
  }
 }
}
