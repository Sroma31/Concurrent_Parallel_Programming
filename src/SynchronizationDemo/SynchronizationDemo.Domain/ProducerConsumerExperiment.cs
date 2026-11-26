using System.Collections;
using System.Dynamic;
 // lo scopo di questo esperimento è quello di capire come funziona il pattern produttore consumatore

public class ProducerConsumerExperiment
{
    private const int BufferSize = 4; //grandezza della tavole in cui metter i piatti con il cibo
    private const int Nproducer = 2; 
    private const int Nconsumers = 2;
    private const int MaxRequests= 20;// numero massimo di richieste
    private const int stopExecution= -1; // valore di stop per i thread


    public void Run()
    {
        //struttura dati per posizionare i prodotti creati e consumati
        Queue<int> Buffer = new();
        
        var spaziDisponibili = new SemaphoreSlim(BufferSize, BufferSize); //semaforo per i produttori
        var elementiDisponibili = new SemaphoreSlim(0, BufferSize);
        var accessoTavola = new SemaphoreSlim(1,1);//accesso alla tavola in maniera mutualmente esclusiva


        Thread[] produttori = new Thread[Nproducer];
        Thread[] consumatori = new Thread[Nconsumers];


        int nextId =0;
        int articoliProdotti = 0;// nuemro articoli totali prodotti
        int articoliConsumati = 0;// nuemro articoli totali consumati       


        // starto i thread dei consumatori e dei produttori    
        for (int i =1; i<= Nconsumers; i++)
        {   

            //i corrisponde all id del thread corrente
            // con ref passo l'area di memoria e non una copia relativa a nextId
            consumatori[i] = new Thread(()=> Consumesomeproduct(i, Buffer, spaziDisponibili, elementiDisponibili, accessoTavola, ref articoliConsumati));
            consumatori[i].Start();
        }

        for (int i =1; i<= Nproducer; i++)
        {   

            //i corrisponde all id del thread corrente
            produttori[i] = new Thread(()=> Makesomeproduct(i, Buffer, spaziDisponibili, elementiDisponibili, accessoTavola, ref nextId, ref articoliProdotti));
            produttori[i].Start();
        }

         // ongni consumatore deve ricevere il proprio stop, altrimenti va in atesa infinita
        for (int i =1; i<= Nconsumers; i++)
        {   
            spaziDisponibili.Wait();
            accessoTavola.Wait();

            try
            {
                Buffer.Enqueue(stopExecution);
                Console.WriteLine("main thread: ho inserito una guardia.");
            }
            finally
            {
                accessoTavola.Release();
            }

            // risveglio un consumatore che attende
            elementiDisponibili.Release();
        }

        //attendo il termin dei cosumatori e dei produttori
        foreach(Thread consumatore in consumatori)
        {
            consumatore.Join();
        }

        foreach(Thread produttore in produttori)
        {
            produttore.Join();
        }
    }


    private static void Consumesomeproduct(int consumerId, Queue<int> Buffer, SemaphoreSlim spaziDisponibili, SemaphoreSlim elementiDisponibili, SemaphoreSlim accessoTavola, ref int articoliConsumati)
    {
        //per sempre finche il thred non viene bloccato esternamente per altri motivi
        while (true)
        {
            //segnalare che non è possibile poter accedere a nuovi fooditems ai produttori.
            elementiDisponibili.Wait();
            int item = 0;

            try
            {
                try
                {
                    accessoTavola.Wait();//se ho questo permesso ovvvero posso accedere alla tavola;                    Buffer
                    item = Buffer.Dequeue(); //rimuovo un elemento dalla mia coda di produzione
                    Console.WriteLine($"consumer id: { consumerId}, Item{item}, Buffer count: {Buffer.Count}");
                }
                finally
                {  
                    accessoTavola.Release();
                }

            }
            catch
            {
                //se fallisce posso avvertire agli altri che possono produrre, restituisco lo spazio
                elementiDisponibili.Release();
            }

            spaziDisponibili.Release();//segnalare che è possibile poter accedere a nuovi fooditems ai produttori.

            if(item == stopExecution)
            {
                Console.WriteLine($"consumer id: { consumerId}, ho ricevuto il segnale di stop, termino il consumo");
                return;
            }
            Thread.Sleep(Random.Shared.Next(100,250));//i consumer aspetteranno empi diversi
            Interlocked.Increment(ref articoliConsumati);
            Console.WriteLine($"consumer id: { consumerId}, Buffer count: {Buffer.Count}"); // con buffer.count posso vedere quanti elementi sono presenti nella coda di produzione
        }

    }

    private static void Makesomeproduct(int producerid, Queue<int> Buffer, SemaphoreSlim spaziDisponibili, SemaphoreSlim elementiDisponibili, SemaphoreSlim accessoTavola, ref int nextId, ref int articoliProdotti)
    {
        //per sempre finche il thred non viene bloccato esternamente per altri motivi
        while (true)
        {
            
            //con ref passo l'area di memoria e non una copia relativa a nextId
            int foodItem = Interlocked.Increment(ref nextId);

            if(foodItem > MaxRequests)
            {
                Console.WriteLine($"producer id: { producerid}, ho raggiunto il numero massimo di richieste, termino la produzione");
                break;
            }

            // per evitare che più thread creino item identici devo gaantire l'unicità
            spaziDisponibili.Wait();

            try
            {
                try
                {
                    accessoTavola.Wait();//se ho questo permesso ovvvero posso accedere alla tavola;                    Buffer
                    Buffer.Enqueue(foodItem); //aggiungo un elemento alla mia coda di produzione
                    Console.WriteLine($"producer id: { producerid}, Item{foodItem}, Buffer count: {Buffer.Count}");
                }
                finally
                {  
                    accessoTavola.Release();
                }

            }
            catch
            {
                //se fallisce posso avvertire agli altri che possono produrre, restituisco lo spazio
                spaziDisponibili.Release();
            }


            //segnalare che non è possibile poter accedere a nuovi fooditems ai consumaotori.
            elementiDisponibili.Release();
            Thread.Sleep(Random.Shared.Next(100,250));//i producer aspetteranno empi diversi
        }
    }
}
