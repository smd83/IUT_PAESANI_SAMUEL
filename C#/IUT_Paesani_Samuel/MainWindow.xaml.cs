using System.IO.Ports;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using ExtendedSerialPort_NS;
using System.Windows.Threading;



namespace IUT_Paesani_Samuel
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        ExtendedSerialPort serialPort1;
        string receivedText = "";
        Robot robot = new Robot();
        public const byte SOF = 0xFE;
        
        public MainWindow()
        {
            InitializeComponent();
            DispatcherTimer timerAffichage;
            serialPort1 = new ExtendedSerialPort("COM6", 115200, Parity.None, 8, StopBits.One);
            serialPort1.DataReceived += SerialPort1_DataReceived;
            serialPort1.Open();
            timerAffichage = new DispatcherTimer();
            timerAffichage.Interval = new TimeSpan(0, 0, 0, 0, 100);
            timerAffichage.Tick += TimerAffichage_Tick; 
            timerAffichage.Start();
            //textBoxRéception.TextWrapping = TextWrapping.NoWrap;
           


        }
        public byte CalculateChecksum(int msgFunction, int msgPayloadLength, byte[] msgPayload)
        {
            byte Checksum = SOF;
            
            Checksum ^= (byte)msgFunction;
            Checksum ^= (byte)((byte)msgFunction >> 8);
            Checksum ^= (byte)msgPayloadLength;
            Checksum ^= (byte)((byte)msgPayloadLength >> 8);
            for (int i = 0; i < msgPayloadLength; i++)
            {
                Checksum ^=msgPayload[i];
            }
            
            return Checksum;
        }
        public void UartEncodeAndSendMessage(int msgFunction,int msgPayloadLength, byte[] msgPayload)
        {
            byte[] trame = new byte[msgPayloadLength + 6];
            int pos = 0;

            trame[pos++] = SOF;
            trame[pos++] = (byte)(msgFunction >> 8);
            trame[pos++] = (byte)(msgFunction >> 0);
            trame[pos++] = (byte)((byte)(msgPayloadLength >> 8)&0xFF);
            trame[pos++] = (byte)(msgPayloadLength & 0xFF);
            for (int i = 0;i < msgPayloadLength; i++)
            {
                trame[pos++] = (byte)(msgPayload[i]&0xFF);
            }
            trame[pos++] = (byte)(CalculateChecksum(msgFunction, msgPayloadLength, msgPayload) & 0xFF);
            serialPort1.Write(trame, 0, trame.Length);
        }
        public enum StateReception
        {
            Waiting,
            FunctionMSB,
            FunctionLSB,
            PayloadLengthMSB,
            PayloadLengthLSB,
            Payload,
            CheckSum
        }
        StateReception rcvState = StateReception.Waiting;
        int msgDecodedFunction = 0;
        int msgDecodedPayloadLength = 0;
        byte[] msgDecodedPayload;
        int msgDecodedPayloadIndex = 0;
        private void DecodeMessage(byte c)
        {
            switch (rcvState)
            {
                case StateReception.Waiting:
                    if (c == SOF)  rcvState = StateReception.FunctionMSB;
break;
                case StateReception.FunctionMSB:
                    msgDecodedFunction = c >> 8;
                    rcvState = StateReception.FunctionLSB;
break;
                case StateReception.FunctionLSB:
                     msgDecodedFunction=c;
                     rcvState = StateReception.PayloadLengthMSB; 
break;
                case StateReception.PayloadLengthMSB:
                    msgDecodedPayloadLength = c >> 8;
                    rcvState = StateReception.PayloadLengthLSB;
break;
                case StateReception.PayloadLengthLSB:
                    msgDecodedPayloadLength = c;
                    rcvState = StateReception.Payload;
break;
                case StateReception.Payload:
                    for (int i = 0; i < msgDecodedPayloadLength; i++)
                    {
                        msgDecodedPayload[i]=c;
                    }
                    rcvState = StateReception.CheckSum;
break;
                case StateReception.CheckSum:
                   byte calculatedChecksum=CalculateChecksum(msgDecodedFunction, msgDecodedPayloadLength, msgDecodedPayload);
if (calculatedChecksum == c)
                    {
                        textBoxRéception.Text = "Réussi"; //Success, on a un message valide
                    }
                    rcvState = StateReception.Waiting;
break;
                default:
                    rcvState = StateReception.Waiting;
                    break;
            }
        }

        private void TimerAffichage_Tick(object? sender, EventArgs e)
        {
            //textBoxRéception.Text += robot.receivedText
            // robot.receivedText = "";
            if (robot.byteListReceived.Count > 0)
            {
                for (int x=0; x < robot.byteListReceived.Count; x++)
                {


                    var c = robot.byteListReceived.Dequeue();
                    DecodeMessage(c);
                    textBoxRéception.Text += c.ToString("X2")+" ";
                     
                }
            }
            
        }

        public void SerialPort1_DataReceived(object sender, DataReceivedArgs e)
        {
             robot.receivedText += Encoding.UTF8.GetString(e.Data, 0, e.Data.Length);
            for (int i = 0; i < e.Data.Length; i++)
            {
               robot.byteListReceived.Enqueue(e.Data[i]);
            }
            robot.receivedText = "";
            
        }

        private void textBoxEmission_TextChanged(object sender, TextChangedEventArgs e)
        {

        }

        static bool color = false;
        private void buttonEnvoyer_Click(object sender, RoutedEventArgs e) {
            color =!color;
            if (color == false)
            {
                buttonEnvoyer.Background = Brushes.Beige;
            }
            else
            {


                buttonEnvoyer.Background = Brushes.RoyalBlue;
            }
                SendMessage();
               
            

        }
        private void buttonClear_Click(object sender, RoutedEventArgs e)
        {
            ClearMessage();
        
        }
        private void buttonTest_Click(object sender, RoutedEventArgs e)
        {
            byte[] byteList = new byte[20]; 
            for(int i = 0; i < 20; i++)
            {
                byteList[i] = (byte)(2 * i);
                //textBoxRéception.Text += byteList[i];
            
            }
            string s = "Bonjour";
            var blist = Encoding.UTF8.GetBytes(s);
            UartEncodeAndSendMessage(0x0080, blist.Length, blist);
           
        }
        private void buttonEnvoyer_KeyUp(object sender, RoutedEventArgs e) { }
        private void buttonTest_KeyUp(object sender, RoutedEventArgs e) { }
        private void buttonClear_KeyUp(object sender, RoutedEventArgs e) { }


        private void textBoxRéception_KeyUp(object sender, KeyEventArgs e)
        { }  
       

        private void SendMessage()
        {
            serialPort1.Write(textBoxEmission.Text);
            //textBoxRéception.Text += "Reçu: " + textBoxEmission.Text + "\n" + "\r";
            //textBoxEmission.Text = "";
            
        }
        private void ClearMessage()
        {
            textBoxRéception.Text = "";
            textBoxEmission.Text = "";
        }

        private void textBoxEmission_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                SendMessage();
            }
            if (e.Key == Key.Delete)
            {
                ClearMessage();
            }

        }
    }
}



