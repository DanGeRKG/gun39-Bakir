using DG.Tweening; // Подключаю библиотеку DOTween
using UnityEngine;

public class ShrekDOTweenMovement : MonoBehaviour
{
    // Путь движения
    [Header("Определение пути движения")]
    [Tooltip("Массив пустых объектов (точек), по которым пройдет персонаж")]
    public Transform[] waypoints;

    // Настройка параметров
    [Header("Настройки параметров движения")]
    public float duration = 5f;       // Продолжительность всего движения по пути
    public float startDelay = 1f;     // Задержка перед стартом анимации 
    public Ease movementEase = Ease.InOutSine; // Кривая изменения

    // Доп ээффекты
    [Header("Дополнительные эффекты")]
    public float targetScale = 1.5f;  
    public Color targetColor = Color.red; 
    public ParticleSystem trailParticles; 

    [Header("Анимация")]
    public Animator animator;         // Ссылка на компонент Animator для запуска бега
    public string runAnimationBool = "isRunning"; 

    private SkinnedMeshRenderer _meshRenderer; // Рендерер для изменения цвета материала

    void Start()
    {
        // Ищем компонент SkinnedMeshRenderer в детях Шрека
        _meshRenderer = GetComponentInChildren<SkinnedMeshRenderer>();

        // Если Аниматор не назначен вручную, находим его сами
        if (animator == null) animator = GetComponent<Animator>();

        // Запускаем логику DOTween
        StartPathAnimation();
    }

    // Реализация движений
    void StartPathAnimation()
    {
        // 1. Преобразуем массив Transform в массив Vector3
        Vector3[] pathPositions = new Vector3[waypoints.Length];
        for (int i = 0; i < waypoints.Length; i++)
        {
            pathPositions[i] = waypoints[i].position;
        }

        // 2. Создаем последовательность
        Sequence shrekSequence = DOTween.Sequence();

        // Добавляем задержку перед стартом всей последовательности
        shrekSequence.PrependInterval(startDelay);

        // Событие перед началом движения: включаем частицы пыли и анимацию бега
        shrekSequence.AppendCallback(() =>
        {
            if (trailParticles != null) trailParticles.Play();
            if (animator != null) animator.SetBool(runAnimationBool, true);
        });

        // PathType.CatmullRom делает путь скругленным и плавным на поворотах
        Tween pathTween = transform.DOPath(pathPositions, duration, PathType.CatmullRom)
            .SetLookAt(0.01f) // Персонаж поворачивается лицом по вектору движения
            .SetEase(movementEase); // Применяем кривую изменения скорости

        // Добавляем движение по пути в нашу общую последовательность
        shrekSequence.Append(pathTween);


        // Доп эффект 1 Изменение масштаба во время движения
        // Увеличиваемся до targetScale за половину времени, а затем возвращаемся обратно
        shrekSequence.Join(transform.DOScale(targetScale, duration / 2f).SetLoops(2, LoopType.Yoyo));

        // Доп эффект 2 Изменение цвета персонажа
        if (_meshRenderer != null)
        {
            // Плавно перекрашиваем материал и возвращаем цвет обратно 
            shrekSequence.Join(_meshRenderer.material.DOColor(targetColor, duration / 2f).SetLoops(2, LoopType.Yoyo));
        }

        // Событие в самом конце: выключаем пыль и останавливаем анимацию бега
        shrekSequence.OnComplete(() =>
        {
            if (trailParticles != null) trailParticles.Stop();
            if (animator != null) animator.SetBool(runAnimationBool, false);
        });

        // -1 означает бесконечное повторение. LoopType.Yoyo заставит Шрека бегать туда-обратно по точкам.
        shrekSequence.SetLoops(-1, LoopType.Yoyo);
    }
}