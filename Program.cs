using System.Windows.Forms;
using System.Drawing;
using System.Numerics;
using System.Linq;
using System.Collections.Generic;
using System;

public class ProgramController
{
    public void initialiseProgram()
    {

        //World dimensions must be an exponent of 2 due to the perlin noise algorithm. Will perhaps find a way around this in some way or the other...
        int worldWidth = 512;
        int worldHeight = 512;
        int noiseIterations = 8;
        double[] octaveWeights = new double[noiseIterations];
        octaveWeights[0] = 1.5;
        octaveWeights[1] = 0.75;
        octaveWeights[2] = 0.095;
        octaveWeights[3] = 0.0625;
        octaveWeights[4] = 0.06;
        octaveWeights[5] = 0.015;
        octaveWeights[6] = 0.0075;
        octaveWeights[7] = 0.00325;

        /*
        octaveWeights[0] = 1.5;
        octaveWeights[1] = 0.55;
        octaveWeights[2] = 0.075;
        octaveWeights[3] = 0.0325;
        octaveWeights[4] = 0.02;
        octaveWeights[5] = 0.015;
        octaveWeights[6] = 0.0075;
        octaveWeights[7] = 0.00325;
        
        at a frequency of 0.04 gives a pretty good scale output with a decent amount of*/
        //Smaller means the blocks are also smaller...
        double frequency = 0.045;

        //Higher means more solid
        double blockThreshold = 0.43;

        int vectorCount = 12;

        WorldContext worldContext = new WorldContext(blockThreshold);

        worldContext.generateWorld(worldWidth, worldHeight, noiseIterations, octaveWeights, frequency, vectorCount);

        CustomWindow window = new CustomWindow(worldContext, (900, 900));

        window.ShowDialog();


    }
}

public class ProgramInitialiser
{
    //A workaround of the 'static' nature of the Main class.
    public static void Main(string[] args)
    {
        ProgramController pc = new ProgramController();
        pc.initialiseProgram();
    }
}

public class CustomWindow : Form
{
    WorldContext worldContext;

    (int width, int height) windowSize;

    float pixelsPerBlock = 6;

    bool renderMode = false;

    public CustomWindow(WorldContext wc, (int width, int height) windowSize)
    {
        this.windowSize = windowSize;
        Size = new Size(windowSize.width, windowSize.height);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        worldContext = wc;
        DoubleBuffered = true;
        this.MouseClick += onClick;
        this.KeyDown += keyPressed;
    }

    public void onClick(Object sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            renderMode = !renderMode;
            this.Refresh();
         }
     }

    public void keyPressed(Object sender, KeyEventArgs e)
    {
        
        if (e.KeyCode == Keys.OemMinus)
        {
            if (pixelsPerBlock > 3)
            {
                pixelsPerBlock -= 0.05f*pixelsPerBlock;
                this.Refresh();
            }
        }
        else if (e.KeyCode == Keys.Oemplus)
        {
            if (pixelsPerBlock < 10)
            {
                pixelsPerBlock += 0.05f*pixelsPerBlock;
                this.Refresh();
            }
        }
        
        
     }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;

        Bitmap lowResolution = new Bitmap((int)(windowSize.width/pixelsPerBlock), (int)(windowSize.height/pixelsPerBlock));
        for (int x = 0; x < (int)(windowSize.width/pixelsPerBlock); x++)
        {
            for (int y = 0; y < (int)(windowSize.height/pixelsPerBlock); y++)
            {
                if (x < worldContext.getNoiseMap().GetLength(0) && y < worldContext.getNoiseMap().GetLength(1))
                {

                    if (renderMode)
                    {
                        if (worldContext.getNoiseMap()[x, y] < worldContext.getBlockThreshold())
                        {
                            //Render as a block:
                            lowResolution.SetPixel(x, y, Color.Black);
                        }
                        else
                        {
                            lowResolution.SetPixel(x, y, Color.White);
                        }
                    }
                    else
                    {
                        int greyscaleValueOfPixel = (int)(worldContext.getNoiseMap()[x, y] * 255);

                        Color greyscaleColor = Color.FromArgb(greyscaleValueOfPixel, greyscaleValueOfPixel, greyscaleValueOfPixel);
                        lowResolution.SetPixel(x, y, greyscaleColor);
                    }
                }
            }
        }

        


        graphics.DrawImage(resizeBitmap(lowResolution, ((int)(worldContext.getNoiseMap().GetLength(0) * pixelsPerBlock), (int)(worldContext.getNoiseMap().GetLength(1) * pixelsPerBlock))), 0, 0);


    }

    public Bitmap resizeBitmap(Bitmap source, (int x, int y) outputSize)
    {
        Bitmap result = new Bitmap(outputSize.x, outputSize.y);
        using (Graphics g = Graphics.FromImage(result))
        {
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
            g.DrawImage(source, 0, 0, outputSize.x, outputSize.y);
        }

        return result;
    }

}

public class WorldContext
{
    double[,] noiseMap;

    double blockThreshold;

    public WorldContext(double blockThreshold)
    {
        this.blockThreshold = blockThreshold;    
    }

    public double getBlockThreshold()
    {
        return blockThreshold;
    }
    public int[] generateRandomisedVectorArray()
    {
        //Returns a list of randomly sorted, unique unit vectors

        int[] initialG = new int[256];

        List<int> possibleNumbers = new List<int>();

        //Assign a random, permuted (non-repeating) vector to each index of g

        for (int i = 0; i < initialG.Length; i++)
        {
            possibleNumbers.Add(i);
        }

        for (int i = 0; i < initialG.Length; i++)
        {
            Random random = new Random();
            int number = possibleNumbers.Count();
            int numberToAssign = possibleNumbers[random.Next(0, possibleNumbers.Count())];
            initialG[i] = numberToAssign;
            possibleNumbers.Remove(numberToAssign);
        }

        int[] g = new int[512];

        for (int i = 0; i < g.Count(); i++)
        {
            g[i] = initialG[i % 255];
        }

        return g;
    }

    public void generateWorld(int worldX, int worldY, int noiseIterations, double[] octaveWeights, double frequency, int vectorCount)
    {
        noiseMap = new double[worldX, worldY];
        int[] g = generateRandomisedVectorArray();
        PerlinNoiseV2 pn = new PerlinNoiseV2(worldX, worldY, noiseIterations, vectorCount);
        noiseMap = pn.generatePerlinNoise(g, worldX, worldY, octaveWeights, frequency);
    }

    public double[,] getNoiseMap()
    {
        return noiseMap;
     }
}

public class PerlinNoiseV2
{
    List<double[,]> pixelOctaves = new List<double[,]>();

    Vector2[] randomisedUnitVectors;
    public PerlinNoiseV2(int outputSizeX, int outputSizeY, int octaveCount, int vectorCount)
    {
        randomisedUnitVectors = new Vector2[vectorCount];
        for (int octaves = 0; octaves < octaveCount; octaves++)
        {
            pixelOctaves.Add(new double[outputSizeX, outputSizeY]);
        }
    }

    public void randomiseVectorArray(int[] g)
    {
        double radiansPerIndex = 2 * Math.PI / randomisedUnitVectors.Count();

        for (int i = 0; i < randomisedUnitVectors.Count(); i++)
        {
            randomisedUnitVectors[i] = Vector2.Create((float)Math.Cos(radiansPerIndex * g[i]), (float)Math.Sin(radiansPerIndex * g[i]));
        }
     }


    public double[,] generatePerlinNoise(int[] g, int noiseOutputSizeX, int noiseOutputSizeY, double[] octaveWeights, double frequency)
    {
        double[,] noiseOutput = new double[noiseOutputSizeX, noiseOutputSizeY];

        randomiseVectorArray(g);

        for (int i = 0; i < pixelOctaves.Count(); i++)
        {
            //pixelOctaves[i] = randomlyInitialisePixelArray(pixelOctaves[i]);
            pixelOctaves[i] = perlinAlgorithm(pixelOctaves[i], frequency * Math.Pow(2, i), g);
            noiseOutput = addNoiseToOutput(noiseOutput, pixelOctaves[i], octaveWeights[i]);
        }


        return noiseOutput;
    }

    public double[,] addNoiseToOutput(double[,] currentNoise, double[,] newNoise, double octaveWeight)
    {
        double[,] cumulatedNoise = new double[currentNoise.GetLength(0), currentNoise.GetLength(1)];

        for (int x = 0; x < currentNoise.GetLength(0); x++)
        {
            for (int y = 0; y < currentNoise.GetLength(1); y++)
            {
                double cumulateNoise = currentNoise[x, y] + octaveWeight * newNoise[x, y];
                double boundedNoise = cumulateNoise/(1+octaveWeight);
                cumulatedNoise[x, y] = boundedNoise;
                
            }
        }

        return cumulatedNoise;
    }
    public double[,] perlinAlgorithm(double[,] pixels, double frequency, int[] g)
    {
        for (int x = 0; x < pixels.GetLength(0); x++)
        {
            for (int y = 0; y < pixels.GetLength(1); y++)
            {

                //Multiply the location by a small 'frequency' value
                Vector2 location = Vector2.Create((float)frequency * x, (float)frequency * y);

                int X = (int)Math.Floor(location.X) % 255;
                int Y = (int)Math.Floor(location.Y) % 255;

                float xlocal = (float)(location.X - Math.Floor(location.X));
                float ylocal = (float)(location.Y - Math.Floor(location.Y));

                Vector2 topLeft = Vector2.Create(xlocal, ylocal);
                Vector2 topRight = Vector2.Create(xlocal - 1, ylocal);
                Vector2 bottomLeft = Vector2.Create(xlocal, ylocal - 1);
                Vector2 bottomRight = Vector2.Create(xlocal - 1, ylocal -1);

                int topLeftValue = g[g[X] + Y];
                int topRightValue = g[g[X + 1] + Y];
                int bottomLeftValue = g[g[X] + Y + 1];
                int bottomRightValue = g[g[X + 1] + Y + 1];

                double dotTopLeft = Vector2.Dot(topLeft, getConstantVector(topLeftValue));
                double dotTopRight = Vector2.Dot(topRight, getConstantVector(topRightValue));
                double dotBottomLeft = Vector2.Dot(bottomLeft, getConstantVector(bottomLeftValue));
                double dotBottomRight = Vector2.Dot(bottomRight, getConstantVector(bottomRightValue));

                

                double xf = fadeFunction(xlocal);
                double yf = fadeFunction(ylocal);

                double noise = Lerp(xf,
                Lerp(yf, dotTopLeft, dotBottomLeft),
                Lerp(yf, dotTopRight, dotBottomRight));

                if (noise > 1)
                {
                    Console.WriteLine("At this pixel-");
                    Console.WriteLine("Noise: " + noise);
                    Console.WriteLine("xf & yf: " + xf + ", " + yf);
                }

                pixels[x, y] = (noise+1)/2;
            }
        }

        return pixels;
    }

    public Vector2 getConstantVector(int value)
    {
        Vector2 constantVector;

        /*

        int determinator = value % 4;

        if (determinator == 0)
        {
            constantVector = Vector2.Create(1f, 1f);
        }
        else if (determinator == 1)
        {
            constantVector = Vector2.Create(-1f, -1f);
         }
         else if (determinator == 2)
        {
            constantVector = Vector2.Create(1f, -1f);
         }
         else 
        {
            constantVector = Vector2.Create(-1f, 1f);
         }
        */

        
        constantVector = randomisedUnitVectors[value % randomisedUnitVectors.Count()];

        return constantVector;
    }
    public double[] dotProduct(Vector2[,] unitSquareVector, Vector2[,] differenceVector)
    {
        //A method returning a list of dot products in English reading order
        double[] dotProducts = new double[4];

        //Both vector arrays are 2x2 but it is easier to read and implement using for loops
        for (int y = 0; y < unitSquareVector.GetLength(0); y++)
        {
            for (int x = 0; x < unitSquareVector.GetLength(1); x++)
            {
                dotProducts[x + 2 * y] = Vector2.Dot(unitSquareVector[x, y], differenceVector[x, y]);
            }
        }

        return dotProducts;
    }

       public double fadeFunction(double t)
    {
        //Perlins improved fade function: 6^t5 -15t^4 +10t^3
        double fadeFunctionValue = 6.0 * Math.Pow(t, 5) - 15.0 * Math.Pow(t, 4) + 10.0 * Math.Pow(t, 3);
        return fadeFunctionValue;
    }

    public double Lerp(double t, double v1, double v2)
    {
        double lerp = v1 + t * (v2 - v1);

        return lerp;
     }
}