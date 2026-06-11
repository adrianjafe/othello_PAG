using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class Node
{
    public Tile[] board = new Tile[Constants.NumTiles];
    public Node parent;
    public List<Node> childList = new List<Node>();
    public int type;//Constants.MIN o Constants.MAX
    public double utility;
    public double alfa;
    public double beta;

    public Node(Tile[] tiles)
    {
        for (int i = 0; i < tiles.Length; i++)
        {
            this.board[i] = new Tile();
            this.board[i].value = tiles[i].value;
        }

    } 
}



public class Player : MonoBehaviour
{
    public int turn;    
    private BoardManager boardManager;
    private const int DEPTH = 4;

    //Casillas mas importantes de othello
    private static int[] CORNERS = { 0, 7, 56, 63 };

    //Casillas malas de ocupar, adyacentes a las esquinas
    private static int[] ADJACENTS = { 1, 6, 8, 9, 14, 15, 48, 49, 54, 55, 57, 62 };


    void Start()
    {
        boardManager = GameObject.FindGameObjectWithTag("BoardManager").GetComponent<BoardManager>();
    }

    /*
     * Entrada: Dado un tablero
     * Salida: Posición donde mueve  
     */
    public int SelectTile(Tile[] board)
    {
        //Turno de inicio del arbol
        int ogTurn = turn;

        //Generamos el nodo raíz del árbol (MAX)
        Node root = new Node(board);
        root.type = Constants.MAX;

        //Declaramos el valor inicial de alfa y beta
        root.alfa = double.NegativeInfinity;
        root.beta = double.PositiveInfinity;

        //Movimientos posibles desde la raiz
        List<int> selectableTiles = boardManager.FindSelectableTiles(board, turn);

        //Generamos el arbol MINIMAX completo desde la raiz
        GenerarArbol(root, DEPTH, turn);

        Minimax(root);

        turn = ogTurn;

        int bestMove = selectableTiles[0];
        double bestUtility = double.NegativeInfinity;

        for (int i = 0; i < root.childList.Count && i < selectableTiles.Count; i++)
        {
            if (root.childList[i].utility > bestUtility)
            {
                bestUtility = root.childList[i].utility;
                bestMove = selectableTiles[i];
            }
        }

        //Mensaje de debugging
        Debug.Log("IA mueve a casilla: " + bestMove + " con utilidad: " + bestUtility);

        return bestMove;
    }

        /*foreach (int s in selectableTiles)
        {
            //Creo un nuevo nodo hijo con el tablero padre
            Node n = new Node(root.board);
            //Lo añadimos a la lista de nodos hijo
            root.childList.Add(n);
            //Enlazo con su padre
            n.parent = root;
            //En nivel 1, los hijos son MIN
            n.type = Constants.MIN;
            //Aplico un movimiento, generando un nuevo tablero con ese movimiento
            boardManager.Move(n.board, s, turn);
            //si queremos imprimir el nodo generado (tablero hijo)
            //boardManager.PrintBoard(n.board);
        }

        //Selecciono un movimiento aleatorio. Esto habrá que modificarlo para elegir el mejor movimiento según MINIMAX
        int movimiento = Random.Range(0, selectableTiles.Count);*/

        void GenerarArbol(Node nodo,int depth, int currentTurn)
        {
            //Profundidad 0, nodo terminal, no generara mas hijos
            if (depth == 0) return;

            //El turno del siguiente rival, para que el algoritmo detecte que es el turno del rival
            int nextTurn = -currentTurn;

            //Encontrar los posibles movimientos del turno
            List<int> moves = boardManager.FindSelectableTiles(nodo.board, currentTurn);
            
                        
            if(moves.Count == 0) {
                //Si no hay movimientos posibles, el turno se pasa y el nodo hijo pasa a ser los mismos valores con el nodo anterior
                Node passNode = new Node(nodo.board);
                passNode.parent = nodo;
                passNode.type = (nodo.type == Constants.MAX) ? Constants.MIN : Constants.MAX;
                passNode.alfa = nodo.alfa;
                passNode.beta = nodo.beta;
                nodo.childList.Add(passNode);

                //Seguimos generando arbol con el turno contrario
                GenerarArbol(passNode, depth - 1, nextTurn);
            }
            else
            {
                foreach(int move in moves)
                {
                    //Hacemos un nodo con el tablero del padre y el nodo anterior pasa a ser el padre del nuevo nodo
                    Node child = new Node(nodo.board);
                    child.parent = nodo;
                    child.type = (nodo.type == Constants.MAX) ? Constants.MIN : Constants.MAX;
                    child.alfa = nodo.alfa;
                    child.beta = nodo.beta;


                    boardManager.Move(child.board, move, currentTurn);

                    nodo.childList.Add(child);

                    GenerarArbol(child, depth - 1, nextTurn);
                }
            }
        }

        double Minimax(Node nodo)
        {
            if (nodo.childList.Count == 0)
            {
                nodo.utility = Heuristic_H2(nodo.board);
                return nodo.utility;
            }

            if(nodo.type == Constants.MAX)
            {
                double maxVal = double.NegativeInfinity;
                foreach(Node child in nodo.childList)
                {
                    double val = Minimax(child);
                    if (val > maxVal) maxVal = val;

                    if (maxVal > nodo.alfa) nodo.alfa = maxVal;
                    if (nodo.alfa >= nodo.beta) break;
                }
                nodo.utility = maxVal;
            }
            else
            {
                double minVal = double.PositiveInfinity;
                foreach(Node child in nodo.childList)
                {
                    double val = Minimax(child);
                    if (val < minVal) minVal = val;

                    if (minVal > nodo.beta) nodo.beta = minVal;
                    if (nodo.alfa >= nodo.beta) break;
                }
                nodo.utility = minVal;
            }
            return nodo.utility;
        }

        // ==========================================================
        //  H1 - Basica: diferencia entre fichas
        // ==========================================================
        double Heuristic_H1(Tile[] board)
        {
            Debug.Log("H1");
            int myPieces = boardManager.CountPieces(board, turn);
            int rivalPieces = boardManager.CountPieces(board, -turn);

            return myPieces - rivalPieces;
        }
        
        // ===================================================================
        //  H2 - Estrategica: movilidad + control de esquinas y adjacencias
        // ===================================================================
        double Heuristic_H2(Tile[] board)
        {
            Debug.Log("H2");
            //Movilidad
            int myMoves = boardManager.FindSelectableTiles(board, turn).Count;
            int rivalMoves = boardManager.FindSelectableTiles(board, -turn).Count;

            //Calcula el peso en base a la movilidad de cada jugador
            double mobility = 0;
            if(myMoves + rivalMoves > 0)
            {
                mobility = 100.0 * (myMoves - rivalMoves) / (myMoves + rivalMoves);
            }

            //Calcula el peso en base a quien ocupa alguna de las esquinas
            double cornerScore = 0;
            foreach(int corner in CORNERS)
            {
                if (board[corner].value == turn)
                {
                    cornerScore += 25;
                } else if (board[corner].value == -turn)
                {
                    cornerScore -= 25;
                }
            }

            //Calcula el peso en base a quien ocupa las adjacentes a las esquinas
            double adjacentScore = 0;
            foreach(int adjacent in ADJACENTS)
            {
                if (board[adjacent].value == turn)
                {
                    adjacentScore -= 12;
                } else if (board[adjacent].value == -turn)
                {
                    adjacentScore += 12;
                }
            }

            return mobility + cornerScore + adjacentScore;

        }

        // ================================================================
        //  H3 - Avanzada: estabilidad de fichas
        // ================================================================
        double Heuristic_H3(Tile[] board)
        {
            Debug.Log("H3");
            int myStable = 0;
            int rivalStable = 0;

            for(int i=0;i < Constants.NumTiles; i++)
            {
                if (board[i].value == turn && IsStable(board, i, turn)) myStable++;
                else if (board[i].value == -turn && IsStable(board, i, -turn)) rivalStable++;
            }

            //Lo mismo que en H2 pero un poco mas de peso
            double cornerScore = 0;
            foreach (int corner in CORNERS)
            {
                if (board[corner].value == turn)
                {
                    cornerScore += 30;
                }
                else if (board[corner].value == -turn)
                {
                    cornerScore -= 30;
                }
            }

            double stabilityScore = 0;
            if(myStable + rivalStable > 0)
            {
                stabilityScore = 100.0 * (myStable - rivalStable) / (myStable + rivalStable);
            }

            return stabilityScore + cornerScore;
        }

        bool IsStable(Tile[] board, int tile, int turn)
        {
            //Las esquinas siempre son estables
            foreach(int corner in CORNERS)
            {
                if(tile == corner) return true;
            }

            int row = tile / 8;
            int col = tile % 8;

            bool stableH = IsLineFull(board, tile, 1, 0);
            bool stableV = IsLineFull(board, tile, 0, 1);
            bool stableD1 = IsLineFull(board, tile, 1, 1);
            bool stableD2 = IsLineFull(board, tile, 1, -1);

            return stableH && stableV && stableD1 && stableD2;
        }


        //Leer detalladamente
        bool IsLineFull(Tile[] board, int tile,int dx, int dy)
        {
            int row = tile / 8;
            int col = tile % 8;

            int r = row + dy;
            int c = col + dx;

            while (r >= 0 && r < 8 && c >= 0 && c < 8)
            {
                if (board[r*8+c].value == Constants.Empty) return false;
                r += dy;
                c += dx;
            }

            r = row - dy;
            c = col - dx;
            while (r >= 0 && r < 8 && c >= 0 && c < 8)
            {
                if (board[r * 8 + c].value == Constants.Empty) return false;
                r -= dy;
                c -= dx;
            }
            return true;
        }

        //Mirar de hacer H4, heuristica adaptativa

}

