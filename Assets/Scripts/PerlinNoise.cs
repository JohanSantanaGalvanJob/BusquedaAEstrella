using System.Collections.Generic;
using UnityEngine;

public class PerlinNoise : MonoBehaviour {
    public int width = 21;
    public GameObject wall;
    public int height = 21;

    public int maxWallHeight = 5;
    public float detail = 4f;
    public int seed;

    [SerializeField] Vector3 startPosition;
    [SerializeField] Vector3 endPosition;

    private GameObject[][] maze;

    private List<Cube> openList = new List<Cube>();
    private List<Cube> closedList = new List<Cube>();
    private List<Cube> path = new List<Cube>();

    //PARTE DE PERLIN NOISE

    void Start() {
        seed = Random.Range(100000, 900000);
        GenerateMaze();
    }

    private bool pathCalculated = false;

    private void Update() {
        if (Cube.start != null && Cube.end != null) {

            if (!pathCalculated) {

                startPosition = Cube.start.transform.position;
                endPosition = Cube.end.transform.position;

                walkPathAStar();

                pathCalculated = true;
            }
        } else {
            pathCalculated = false;
        }
    }

    void GenerateMaze() {
        maze = new GameObject[width][];

        for (int i = 0; i < width; i++) {
            maze[i] = new GameObject[height];
        }

        for (int i = 0; i < width; i++) {
            for (int j = 0; j < height; j++) {
                maze[i][j] = Instantiate(wall,
                    new Vector3(i, 0.5f, j),
                    Quaternion.identity);

                maze[i][j].GetComponent<Cube>().floor = false;
            }
        }

        GeneratePath(1, 1);
        PrintMaze();

        // Configurar la cámara
        Camera.main.transform.position = new Vector3(
            (width - 1) / 2f,
            maxWallHeight + 20,
            (height - 1) / 2f
        );

        Camera.main.transform.rotation =
            Quaternion.Euler(90, 0, 0);

        Camera.main.orthographicSize = Mathf.Max(
            height / 2f,
            width / (2f * Camera.main.aspect)
        ) + 1;
    }

    void GeneratePath(int x, int y) {
        maze[x][y].GetComponent<Cube>().floor = true;

        // Direcciones posibles
        int[] directions = { 0, 1, 2, 3 };
        Shuffle(directions);

        // Explorar direcciones posibles
        for (int i = 0; i < directions.Length; i++) {
            int nextX = x + 2 * (directions[i] == 1
                ? 1 : (directions[i] == 3 ? -1 : 0));

            int nextY = y + 2 * (directions[i] == 2
                ? 1 : (directions[i] == 0 ? -1 : 0));

            // Verificar límites y si no ha sido visitada
            if (nextX > 0 && nextX < width - 1 &&
                nextY > 0 && nextY < height - 1 &&
                !maze[nextX][nextY].GetComponent<Cube>().floor) {

                // Romper el muro entre las posiciones
                maze[x + (nextX - x) / 2][y + (nextY - y) / 2]
                    .GetComponent<Cube>().floor = true;

                GeneratePath(nextX, nextY);
            }
        }
    }

    void Shuffle(int[] array) {
        for (int i = array.Length - 1; i > 0; i--) {
            int j = Random.Range(0, i + 1);
            int temp = array[i];
            array[i] = array[j];
            array[j] = temp;
        }
    }

    void PrintMaze() {
        for (int i = 0; i < width; i++) {
            for (int j = 0; j < height; j++) {

                if (maze[i][j].GetComponent<Cube>().floor) {

                    // Convertir el cubo en una losa
                    maze[i][j].transform.localScale =
                        new Vector3(1, 0.1f, 1);

                    maze[i][j].transform.position =
                        new Vector3(i, -0.05f, j);

                    // Cambiar el color a blanco
                    maze[i][j].GetComponent<Renderer>()
                        .material.color = Color.white;
                } else {
                    float noise = Mathf.PerlinNoise(
                        (i + seed) / detail,
                        (j + seed) / detail
                    );

                    int wallHeight = Mathf.RoundToInt(
                        Mathf.Lerp(1, maxWallHeight, noise)
                    );

                    for (int y = 1; y < wallHeight; y++) {
                        Instantiate(wall,
                            new Vector3(i, y + 0.5f, j),
                            Quaternion.identity);
                    }
                }
            }
        }
    }

    //PARTE DE A*

    private Vector3Int[] directions = {
    new Vector3Int(0, 0, 1),
    new Vector3Int(1, 0, 1),
    new Vector3Int(1, 0, 0),
    new Vector3Int(1, 0, -1),
    new Vector3Int(0, 0, -1),
    new Vector3Int(-1, 0, -1),
    new Vector3Int(-1, 0, 0),
    new Vector3Int(-1, 0, 1)
};

    public void walkPathAStar() {

        if (Cube.start != null && Cube.end != null) {

            startPosition = Cube.start.transform.position;
            endPosition = Cube.end.transform.position;

            // Limpiar los costes de la búsqueda anterior
            foreach (Cube cube in openList) {
                cube.clearCost();
            }

            foreach (Cube cube in closedList) {
                cube.clearCost();
            }

            // Limpiar el color del camino anterior
            for (int i = 0; i < path.Count; i++) {

                if (path[i] != Cube.start && path[i] != Cube.end) {
                    path[i].GetComponent<Renderer>()
                        .material.color = Color.white;
                }
            }

            // Vaciar las listas
            openList.Clear();
            closedList.Clear();
            path.Clear();

            // Inicializar los costes del cubo inicial
            Cube.start.gCost = 0;

            Cube.start.hCost = calculateHCost(
                Vector3Int.RoundToInt(startPosition)
            );

            Cube.start.parent = null;

            // Añadir el cubo inicial a la lista abierta
            openList.Add(Cube.start);

            // Comenzar la búsqueda
            while (openList.Count > 0) {

                // Obtener el cubo con menor coste F
                Cube currentCube = getLowestFCost();

                // Mover el cubo a la lista cerrada
                openList.Remove(currentCube);
                closedList.Add(currentCube);

                // Comprobar si hemos llegado al destino
                if (currentCube == Cube.end) {

                    Debug.Log("Destino encontrado");

                    // Reconstruir y pintar el camino de azul
                    reconstructPath();

                    // Mostrar los costes F, G y H
                    showPathCosts();

                    return;
                }

                // Calcular los costes de los vecinos
                calculateCost(currentCube);
            }

            Debug.Log("No se ha encontrado un camino");
        }
    }

    void reconstructPath() {

        Cube currentCube = Cube.end;

        while (currentCube != Cube.start) {

            path.Add(currentCube);

            currentCube = currentCube.parent;
        }

        path.Add(Cube.start);

        // Ordenar el camino desde el inicio hasta el destino
        path.Reverse();

        // Pintar el camino de azul
        for (int i = 0; i < path.Count; i++) {

            if (path[i] != Cube.start && path[i] != Cube.end) {

                path[i].GetComponent<Renderer>()
                    .material.color = Color.blue;
            }
        }
    }

    void calculateCost(Cube currentCube) {

        Vector3Int currentPosition = new Vector3Int(
            (int)currentCube.transform.position.x,
            0,
            (int)currentCube.transform.position.z
        );

        for (int i = 0; i < directions.Length; i++) {

            Vector3Int neighbor = currentPosition + directions[i];

            // Comprobar los límites del laberinto
            if (neighbor.x < 0 || neighbor.x >= width ||
                neighbor.z < 0 || neighbor.z >= height) {
                continue;
            }

            Cube neighborCube = maze[neighbor.x][neighbor.z]
                .GetComponent<Cube>();

            // Ignorar muros y cubos ya explorados
            if (!neighborCube.floor ||
                closedList.Contains(neighborCube)) {
                continue;
            }

            int movementCost = 10;

            // Comprobar si el movimiento es diagonal
            if (directions[i].x != 0 && directions[i].z != 0) {

                // Evitar atravesar las esquinas de los muros
                if (!maze[neighbor.x][currentPosition.z]
                        .GetComponent<Cube>().floor ||
                    !maze[currentPosition.x][neighbor.z]
                        .GetComponent<Cube>().floor) {
                    continue;
                }

                movementCost = 14;
            }

            // Calcular el nuevo coste G
            int newGCost = currentCube.gCost + movementCost;

            // Comprobar si hemos encontrado un camino mejor
            if (newGCost < neighborCube.gCost ||
                !openList.Contains(neighborCube)) {

                neighborCube.gCost = newGCost;

                neighborCube.hCost = calculateHCost(neighbor);

                neighborCube.parent = currentCube;

                if (!openList.Contains(neighborCube)) {
                    openList.Add(neighborCube);
                }
            }
        }
    }

    int calculateHCost(Vector3Int position) {

        int distanceX = Mathf.Abs(
            position.x - (int)endPosition.x
        );

        int distanceZ = Mathf.Abs(
            position.z - (int)endPosition.z
        );

        int diagonal = Mathf.Min(distanceX, distanceZ);
        int straight = Mathf.Abs(distanceX - distanceZ);

        return diagonal * 14 + straight * 10;
    }

    Cube getLowestFCost() {

        Cube lowestCube = openList[0];

        for (int i = 1; i < openList.Count; i++) {

            if (openList[i].fCost < lowestCube.fCost ||
                (openList[i].fCost == lowestCube.fCost &&
                 openList[i].hCost < lowestCube.hCost)) {

                lowestCube = openList[i];
            }
        }

        return lowestCube;
    }

    void showPathCosts() {

        for (int i = 0; i < path.Count; i++) {

            Cube currentCube = path[i];

            // Mostrar costes del camino
            currentCube.showCost();

            Vector3Int currentPosition = new Vector3Int(
                (int)currentCube.transform.position.x,
                0,
                (int)currentCube.transform.position.z
            );

            // Recorrer los ocho vecinos
            for (int j = 0; j < directions.Length; j++) {

                Vector3Int neighbor =
                    currentPosition + directions[j];

                // Comprobar los límites
                if (neighbor.x >= 0 && neighbor.x < width &&
                    neighbor.z >= 0 && neighbor.z < height) {

                    Cube neighborCube = maze[neighbor.x][neighbor.z]
                        .GetComponent<Cube>();

                    // Mostrar únicamente costes calculados por A*
                    if (neighborCube.floor &&
                        (openList.Contains(neighborCube) ||
                         closedList.Contains(neighborCube))) {

                        neighborCube.showCost();
                    }
                }
            }
        }
    }
}