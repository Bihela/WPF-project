using DBBusiness;
using System;
using System.ServiceModel;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace DBClientAsync
{
    public partial class MainWindow : Window
    {
        private ChannelFactory<BusinessServerInterface> chanFactory;
        private BusinessServerInterface foob;

        public MainWindow()
        {
            InitializeComponent();
            InitializeService();
        }

        private void InitializeService()
        {
            try
            {
                var tcp = new NetTcpBinding
                {
                    MaxReceivedMessageSize = 2147483647,
                    MaxBufferSize = 2147483647,
                    ReceiveTimeout = TimeSpan.FromMinutes(10),
                    SendTimeout = TimeSpan.FromMinutes(10),
                    OpenTimeout = TimeSpan.FromMinutes(10),
                    CloseTimeout = TimeSpan.FromMinutes(10),
                    Security = { Mode = SecurityMode.None }
                };
                chanFactory = new ChannelFactory<BusinessServerInterface>(tcp, "net.tcp://localhost:8200/BusinessService");
                foob = chanFactory.CreateChannel();
                int retries = 3;
                while (retries > 0)
                {
                    try
                    {
                        NoItems.Content = "Total Items: " + foob.GetNumEntries();
                        LoadData(0);
                        IndexBox.Text = "0";
                        break;
                    }
                    catch (CommunicationException ex)
                    {
                        retries--;
                        if (retries == 0)
                        {
                            MessageBox.Show($"Initialization error after retries: {ex.Message}");
                            return;
                        }
                        System.Threading.Thread.Sleep(1000);
                        if (foob is ICommunicationObject channel)
                        {
                            try { channel.Close(); } catch { }
                            foob = chanFactory.CreateChannel();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Initialization error: {ex.Message}");
            }
        }

        private void IndexButton_OnClick(object sender, RoutedEventArgs e)
        {
            try
            {
                if (int.TryParse(IndexBox.Text, out var index))
                {
                    LoadData(index);
                }
                else
                {
                    MessageBox.Show($"\"{IndexBox.Text}\" is not a valid integer...");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Index search error: {ex.Message}");
                SetGuiWaitingState(false);
            }
        }

        private async void SearchButton_OnClick(object sender, RoutedEventArgs e)
        {
            try
            {
                string lastName = SearchBox.Text.Trim();
                if (string.IsNullOrWhiteSpace(lastName))
                {
                    MessageBox.Show("Please enter a valid last name.");
                    return;
                }
                if (!System.Text.RegularExpressions.Regex.IsMatch(lastName, @"^[a-zA-Z]+$"))
                {
                    MessageBox.Show("Last name must contain only letters.");
                    return;
                }

                SetGuiWaitingState(true);

                var cts = new CancellationTokenSource(TimeSpan.FromSeconds(25));
                try
                {
                    var task = Task.Run(() =>
                    {
                        try
                        {
                            foob.SearchByLastName(lastName, out uint acctNo, out uint pin, out int bal, out string fName, out int index, out string lName);
                            return (acctNo, pin, bal, fName, index, lName);
                        }
                        catch (FaultException ex)
                        {
                            throw; 
                        }
                        catch (CommunicationException ex)
                        {
                            if (foob is ICommunicationObject channel)
                            {
                                try { channel.Close(); } catch { }
                                foob = chanFactory.CreateChannel();
                            }
                            throw;
                        }
                    }, cts.Token);

                    if (await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(25), cts.Token)).ConfigureAwait(false) != task)
                    {
                        cts.Cancel();
                        throw new OperationCanceledException("Search timed out after 25 seconds.");
                    }

                    var result = await task.ConfigureAwait(false);

                    Dispatcher.Invoke(() =>
                    {
                        FirstName.Text = result.fName;
                        LastName.Text = result.lName;
                        Balance.Text = result.bal.ToString("C");
                        AcctNo.Text = result.acctNo.ToString();
                        Pin.Text = result.pin.ToString("D4");
                        IndexBox.Text = result.index.ToString();
                        SetGuiWaitingState(false);
                    });
                }
                catch (FaultException ex)
                {
                    Dispatcher.Invoke(() =>
                    {
                        SetGuiWaitingState(false);
                        MessageBox.Show(ex.Message); 
                    });
                }
                catch (CommunicationException ex)
                {
                    Dispatcher.Invoke(() =>
                    {
                        SetGuiWaitingState(false);
                        MessageBox.Show($"Search communication error: {ex.Message}");
                        if (foob is ICommunicationObject channel)
                        {
                            try { channel.Close(); } catch { }
                            foob = chanFactory.CreateChannel();
                        }
                    });
                }
                catch (OperationCanceledException)
                {
                    Dispatcher.Invoke(() =>
                    {
                        SetGuiWaitingState(false);
                        MessageBox.Show("Search timed out after 25 seconds.");
                    });
                }
                catch (AggregateException ex)
                {
                    Dispatcher.Invoke(() =>
                    {
                        SetGuiWaitingState(false);
                        var inner = ex.Flatten().InnerException;
                        if (inner is FaultException faultEx)
                        {
                            MessageBox.Show(faultEx.Message);
                        }
                        else if (inner is CommunicationException commEx)
                        {
                            MessageBox.Show($"Search communication error: {commEx.Message}");
                            if (foob is ICommunicationObject channel)
                            {
                                try { channel.Close(); } catch { }
                                foob = chanFactory.CreateChannel();
                            }
                        }
                        else
                        {
                            MessageBox.Show($"Search error: {inner?.Message ?? ex.Message}");
                        }
                    });
                }
                catch (Exception ex)
                {
                    Dispatcher.Invoke(() =>
                    {
                        SetGuiWaitingState(false);
                        MessageBox.Show($"Search error: {ex.Message}");
                    });
                }
                finally
                {
                    cts.Dispose();
                }
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() =>
                {
                    SetGuiWaitingState(false);
                    MessageBox.Show($"Search error: {ex.Message}");
                });
            }
        }

        private void SetGuiWaitingState(bool waiting)
        {
            Dispatcher.Invoke(() =>
            {
                FirstName.IsReadOnly = waiting;
                LastName.IsReadOnly = waiting;
                Balance.IsReadOnly = waiting;
                AcctNo.IsReadOnly = waiting;
                Pin.IsReadOnly = waiting;
                IndexButton.IsEnabled = !waiting;
                SearchButton.IsEnabled = !waiting;
                SearchProgress.IsIndeterminate = waiting;
            });
        }

        private void LoadData(int index)
        {
            try
            {
                SetGuiWaitingState(true);
                if (foob is ICommunicationObject channel && channel.State == CommunicationState.Faulted)
                {
                    try { channel.Close(); } catch { }
                    foob = chanFactory.CreateChannel();
                }

                foob.GetValuesForEntry(index, out uint acctNo, out uint pin, out int bal, out string fName, out string lName);

                Dispatcher.Invoke(() =>
                {
                    FirstName.Text = fName;
                    LastName.Text = lName;
                    Balance.Text = bal.ToString("C");
                    AcctNo.Text = acctNo.ToString();
                    Pin.Text = pin.ToString("D4");
                    SetGuiWaitingState(false);
                });
            }
            catch (FaultException<IndexOutOfRangeFault> exception)
            {
                Dispatcher.Invoke(() =>
                {
                    SetGuiWaitingState(false);
                    MessageBox.Show(exception.Detail.Issue);
                });
            }
            catch (CommunicationException ex)
            {
                Dispatcher.Invoke(() =>
                {
                    SetGuiWaitingState(false);
                    MessageBox.Show($"Communication error: {ex.Message}");
                    if (foob is ICommunicationObject channel)
                    {
                        try { channel.Close(); } catch { }
                        foob = chanFactory.CreateChannel();
                    }
                });
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() =>
                {
                    SetGuiWaitingState(false);
                    MessageBox.Show($"Error loading data: {ex.Message}");
                });
            }
        }
    }
}