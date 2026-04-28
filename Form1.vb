Imports System.Net.Http
Imports Newtonsoft.Json.Linq
Imports Guna.Charts.WinForms

Public Class Form1
    Private ReadOnly client As New HttpClient()
    Private ReadOnly currencies As String() = {"USD", "EUR", "GBP", "JPY", "CAD", "AUD", "CHF", "CNY", "INR", "TZS", "KES", "ZAR"}

    Private Sub Form1_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        comboChangingTo.Items.AddRange(currencies)
        comboChangedTo.Items.AddRange(currencies)
        comboChangingTo.SelectedItem = "USD"
        comboChangedTo.SelectedItem = "TZS"
        LabelResults.Text = "Ready"
    End Sub

    Private Async Sub btnExchange_Click(sender As Object, e As EventArgs) Handles btnExchange.Click
        If String.IsNullOrWhiteSpace(textAmountToChange.Text) Then
            LabelResults.Text = "Enter amount"
            Return
        End If

        Dim amount As Double
        If Not Double.TryParse(textAmountToChange.Text, amount) Then
            LabelResults.Text = "Invalid number"
            Return
        End If

        Dim fromCurr As String = comboChangingTo.Text
        Dim toCurr As String = comboChangedTo.Text

        btnExchange.Enabled = False
        LabelResults.Text = "Converting..."

        Dim result As Double? = Await ConvertCurrencyAsync(fromCurr, toCurr, amount)

        If result.HasValue Then
            LabelResults.Text = $"{amount:N2} {fromCurr} = {result.Value:N2} {toCurr}"
            Await LoadHistoricalGraph(fromCurr, toCurr)
        Else
            LabelResults.Text = "Conversion failed. Check network or try again."
        End If

        btnExchange.Enabled = True
    End Sub

    Private Async Function ConvertCurrencyAsync(fromCurr As String, toCurr As String, amount As Double) As Task(Of Double?)
        ' Primary API (Frankfurter)
        Try
            Dim url As String = $"https://api.frankfurter.app/latest?from={fromCurr}&to={toCurr}"
            Dim response As String = Await client.GetStringAsync(url)
            Dim json = JObject.Parse(response)
            If json("rates") IsNot Nothing AndAlso json("rates")(toCurr) IsNot Nothing Then
                Dim rate As Double = json("rates")(toCurr).Value(Of Double)()
                Return amount * rate
            End If
        Catch
            ' Primary failed – just move to fallback
        End Try

        ' Fallback (ExchangeRate-API, keyless)
        Return Await FallbackConversion(fromCurr, toCurr, amount)
    End Function

    Private Async Function FallbackConversion(fromCurr As String, toCurr As String, amount As Double) As Task(Of Double?)
        Try
            Dim fallbackUrl As String = $"https://api.exchangerate-api.com/v4/latest/{fromCurr}"
            Dim fallbackResponse As String = Await client.GetStringAsync(fallbackUrl)
            Dim fallbackJson = JObject.Parse(fallbackResponse)
            Dim rate As Double = fallbackJson("rates")(toCurr).Value(Of Double)()
            Return amount * rate
        Catch
            Return Nothing
        End Try
    End Function

    Private Async Function LoadHistoricalGraph(baseCurr As String, targetCurr As String) As Task
        Try
            Dim supported As New List(Of String) From {"USD", "EUR", "GBP", "JPY", "CAD", "AUD", "CHF", "CNY"}
            If Not supported.Contains(baseCurr) OrElse Not supported.Contains(targetCurr) Then
                chartCurrencyGraph.Datasets.Clear()
                chartCurrencyGraph.Update()
                Return
            End If

            Dim endDate As String = DateTime.Now.ToString("yyyy-MM-dd")
            Dim startDate As String = DateTime.Now.AddDays(-7).ToString("yyyy-MM-dd")
            Dim url As String = $"https://api.frankfurter.app/{startDate}..{endDate}?from={baseCurr}&to={targetCurr}"
            Dim response As String = Await client.GetStringAsync(url)
            Dim data = JObject.Parse(response)
            Dim rates As JObject = data("rates")

            If rates Is Nothing OrElse rates.Count = 0 Then Return

            Dim dataset As New GunaSplineAreaDataset()
            dataset.Label = $"{baseCurr}/{targetCurr} (last 7 days)"
            dataset.FillColor = Color.FromArgb(120, 0, 150, 0)
            dataset.BorderColor = Color.Green

            For Each prop In rates.Properties()
                Dim rate As Double = prop.Value(targetCurr).Value(Of Double)()
                dataset.DataPoints.Add(prop.Name, rate)
            Next

            chartCurrencyGraph.Datasets.Clear()
            chartCurrencyGraph.Datasets.Add(dataset)
            chartCurrencyGraph.Update()
        Catch
            ' Silent fail
        End Try
    End Function

    ' If you have a swap button on the form, uncomment this – but make sure the button is named btnSwap
    ' and it is declared WithEvents in the designer. Otherwise, delete this method entirely.
    ' Private Sub btnSwap_Click(sender As Object, e As EventArgs) Handles btnSwap.Click
    '     Dim temp = comboChangingTo.Text
    '     comboChangingTo.Text = comboChangedTo.Text
    '     comboChangedTo.Text = temp
    '     If Not String.IsNullOrWhiteSpace(textAmountToChange.Text) Then
    '         btnExchange.PerformClick()
    '     End If
    ' End Sub
End Class