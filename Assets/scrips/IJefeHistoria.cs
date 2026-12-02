using UnityEngine;

// Lo implementan los enemigos que la historia usa como jefes de nivel (Acolito, Enemigo y BossFinal).
// Historia los coloca al final de su nivel, les da la vida de jefe y sabe cuándo mueren.
public interface IJefeHistoria
{
    float VidaFraccion { get; }   // 1 = vida completa, 0 = muerto
    bool EstaMuerto { get; }
    void ConfigurarJefe(string nombre, float vida);
    void ColocarEn(Vector3 posicion);
}
