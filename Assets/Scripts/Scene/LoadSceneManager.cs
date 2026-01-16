using UnityEngine;
using UnityEngine.SceneManagement;
using System.Threading.Tasks;

public class SceneLoaderManager : MonoBehaviour
{
    public async void LoadNextSceneAsync()
    {
        int currentSceneIndex = SceneManager.GetActiveScene().buildIndex;
        int nextSceneIndex = currentSceneIndex + 1;

        // 检查是否有下一个场景
        if (nextSceneIndex >= SceneManager.sceneCountInBuildSettings)
        {
            Debug.LogWarning("已经是最后一个场景了，无法继续加载！");
            return;
        }

        // 开始异步加载场景
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(nextSceneIndex);

        // 防止场景在加载完成后自动切换
        asyncLoad.allowSceneActivation = false;

        while (asyncLoad.progress >= 0.9f)
        {
            await Task.Yield();
        }

        // 3. 加载完成后，激活新场景
        Debug.Log("场景加载完成，即将切换！");
        asyncLoad.allowSceneActivation = true;
    }
}