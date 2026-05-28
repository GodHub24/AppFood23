using System.Text.Json;
using AppFood.Models;
using Microsoft.Maui.Storage;

namespace AppFood.Services
{
    public static class OfflineTestStore
    {
        private const string CommunityPostsKeyPrefix = "appfood.offline.community.v1";
        private const string FavoritesKeyPrefix = "appfood.offline.favorites.v1";
        private const string LocalRecipeImage = "launch_hero.png";

        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            PropertyNameCaseInsensitive = true
        };

        public static TokenPayload CreateTokens() => new()
        {
            AccessToken = "offline-access-token",
            AccessTokenExpiresAtUtc = DateTime.UtcNow.AddDays(30),
            RefreshToken = "offline-refresh-token",
            RefreshTokenExpiresAtUtc = DateTime.UtcNow.AddDays(30)
        };

        public static UserProfileState CreateDefaultProfile() => new()
        {
            FullName = "Офлайн тестер",
            Nickname = "offline_tester",
            Email = "offline@test.local",
            Phone = "+7 000 000-00-00",
            Gender = "Не указывать",
            Height = 175,
            Weight = 70,
            Goal = "Тест приложения",
            SportActivity = "Без спорта",
            Language = "Русский"
        };

        public static UserProfileState CreateProfileFromLogin(string login)
        {
            UserProfileState profile = CreateDefaultProfile();
            string safeLogin = (login ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(safeLogin))
            {
                return profile;
            }

            profile.FullName = safeLogin.Contains('@') ? "Офлайн тестер" : safeLogin;
            profile.Nickname = BuildNickname(safeLogin);
            profile.Email = safeLogin.Contains('@') ? safeLogin : profile.Email;
            return profile;
        }

        public static RecipeGenerationResponse GenerateRecipe(RecipeGenerationRequest request)
        {
            List<string> ingredients = BuildIngredientList(request);
            string heroIngredient = ingredients.Count > 0 ? StripAmount(ingredients[0]) : "овощи";
            string title = string.IsNullOrWhiteSpace(request.DishName)
                ? BuildTitle(request, heroIngredient)
                : request.DishName.Trim();

            int portions = Math.Max(1, request.Portions);
            int calories = request.Calories > 0 ? request.Calories : 520;
            int proteins = request.Proteins > 0 ? request.Proteins : Math.Max(18, calories / 28);
            int fats = request.Fats > 0 ? request.Fats : Math.Max(12, calories / 45);
            int carbs = request.Carbs > 0 ? request.Carbs : Math.Max(35, calories / 10);
            int fiber = request.Fiber > 0 ? request.Fiber : 7;
            int cookingTime = request.CookingTimeMinutes > 0 ? request.CookingTimeMinutes : 30;

            GeneratedRecipe recipe = new()
            {
                Title = title,
                AuthorName = string.IsNullOrWhiteSpace(AppSession.CurrentNickname)
                    ? "offline_tester"
                    : AppSession.CurrentNickname,
                Description = "Локальный тестовый рецепт без обращения к серверу и внешнему AI.",
                ImageUrl = LocalRecipeImage,
                Price = Math.Max(150, request.CostBudget > 0 ? request.CostBudget : 390),
                Proteins = proteins,
                Fats = fats,
                Carbs = carbs,
                Fiber = fiber,
                Calories = calories,
                MealType = string.IsNullOrWhiteSpace(request.MealType) ? "Любой" : request.MealType,
                Portions = portions,
                Vitamins = request.Vitamins.Count > 0 ? string.Join(", ", request.Vitamins) : "A, C, B6",
                MacroElements = string.IsNullOrWhiteSpace(request.MacroMarker) ? "Белки, жиры, углеводы" : request.MacroMarker,
                MicroElements = string.IsNullOrWhiteSpace(request.MicroMarker) ? "Калий, магний" : request.MicroMarker,
                CookingTimeMinutes = cookingTime,
                SatietyIndex = request.SatietyIndex > 0 ? request.SatietyIndex : 7,
                Workout = string.IsNullOrWhiteSpace(request.WorkoutStage) ? "Без тренировки" : request.WorkoutStage,
                Ingredients = ingredients,
                Steps = BuildSteps(title, ingredients, cookingTime)
            };

            return new RecipeGenerationResponse
            {
                Message = "Офлайн-рецепт готов. Используются локальные демо-данные.",
                Prompt = "OFFLINE_TEST_MODE",
                Recipe = recipe
            };
        }

        public static FridgeAnalyzeResponse AnalyzeFridge(string? filePath, string manualProducts)
        {
            List<string> products = SplitTerms(manualProducts).ToList();
            if (products.Count == 0 && !string.IsNullOrWhiteSpace(filePath))
            {
                products.AddRange(new[] { "яйца", "сыр", "помидоры", "зелень" });
            }

            if (products.Count == 0)
            {
                products.AddRange(new[] { "курица", "рис", "морковь" });
            }

            AppSession.SetFridgeProducts(products);
            return new FridgeAnalyzeResponse
            {
                Message = "Офлайн-анализ готов. Список можно редактировать вручную.",
                Products = products
            };
        }

        public static List<CommunityRecipePost> GetCommunityPosts(RecipeFeedFilter filter)
        {
            List<CommunityRecipePost> posts = LoadCommunityPosts();
            posts.AddRange(BuildDemoPosts());

            return posts
                .Where(post => MatchesFilter(post.Recipe, filter))
                .OrderByDescending(post => post.CreatedAt)
                .ToList();
        }

        public static CommunityRecipePost PublishPost(PublishRecipePostRequest request)
        {
            List<CommunityRecipePost> posts = LoadCommunityPosts();
            CommunityRecipePost post = new()
            {
                Id = NextLocalId(posts.Select(item => item.Id)),
                UserId = request.UserId,
                AuthorNickname = string.IsNullOrWhiteSpace(AppSession.CurrentNickname)
                    ? "offline_tester"
                    : AppSession.CurrentNickname,
                PostText = string.IsNullOrWhiteSpace(request.PostText)
                    ? "Офлайн-публикация тестового рецепта."
                    : request.PostText,
                CreatedAt = DateTime.UtcNow,
                Likes = 0,
                Views = 1,
                Recipe = request.Recipe
            };

            posts.Insert(0, post);
            SaveCommunityPosts(posts);
            return post;
        }

        public static bool DeleteCommunityPost(int postId, int userId)
        {
            List<CommunityRecipePost> posts = LoadCommunityPosts();
            int removed = posts.RemoveAll(post => post.Id == postId && post.UserId == userId);
            if (removed <= 0)
            {
                return false;
            }

            SaveCommunityPosts(posts);
            return true;
        }

        public static List<FavoriteRecipeDto> GetFavorites(int userId)
        {
            return LoadFavorites(userId)
                .OrderByDescending(favorite => favorite.CreatedAt)
                .ToList();
        }

        public static ToggleFavoriteResponse ToggleFavorite(ToggleFavoriteRequest request)
        {
            List<FavoriteRecipeDto> favorites = LoadFavorites(request.UserId);
            string key = RecipeKeyHelper.Build(request.Recipe);
            int existingIndex = favorites.FindIndex(favorite =>
                string.Equals(favorite.RecipeKey, key, StringComparison.OrdinalIgnoreCase));

            if (existingIndex >= 0)
            {
                favorites.RemoveAt(existingIndex);
                SaveFavorites(request.UserId, favorites);
                return new ToggleFavoriteResponse { IsFavorite = false };
            }

            FavoriteRecipeDto favorite = new()
            {
                Id = NextLocalId(favorites.Select(item => item.Id)),
                UserId = request.UserId,
                RecipeKey = key,
                CreatedAt = DateTime.UtcNow,
                Recipe = request.Recipe
            };

            favorites.Insert(0, favorite);
            SaveFavorites(request.UserId, favorites);
            return new ToggleFavoriteResponse
            {
                IsFavorite = true,
                Favorite = favorite
            };
        }

        private static List<CommunityRecipePost> LoadCommunityPosts()
        {
            return Load<List<CommunityRecipePost>>(CommunityPostsKey()) ?? new List<CommunityRecipePost>();
        }

        private static void SaveCommunityPosts(List<CommunityRecipePost> posts)
        {
            Save(CommunityPostsKey(), posts);
        }

        private static List<FavoriteRecipeDto> LoadFavorites(int userId)
        {
            return Load<List<FavoriteRecipeDto>>(FavoritesKey(userId)) ?? new List<FavoriteRecipeDto>();
        }

        private static void SaveFavorites(int userId, List<FavoriteRecipeDto> favorites)
        {
            Save(FavoritesKey(userId), favorites);
        }

        private static T? Load<T>(string key)
        {
            try
            {
                string json = Preferences.Default.Get(key, string.Empty);
                return string.IsNullOrWhiteSpace(json)
                    ? default
                    : JsonSerializer.Deserialize<T>(json, JsonOptions);
            }
            catch
            {
                return default;
            }
        }

        private static void Save<T>(string key, T value)
        {
            string json = JsonSerializer.Serialize(value, JsonOptions);
            Preferences.Default.Set(key, json);
        }

        private static string CommunityPostsKey()
        {
            int userId = AppSession.CurrentUserId > 0 ? AppSession.CurrentUserId : 0;
            return $"{CommunityPostsKeyPrefix}.{userId}";
        }

        private static string FavoritesKey(int userId)
        {
            int normalizedUserId = userId > 0 ? userId : AppSession.CurrentUserId;
            return $"{FavoritesKeyPrefix}.{normalizedUserId}";
        }

        private static List<CommunityRecipePost> BuildDemoPosts()
        {
            RecipeGenerationRequest breakfastRequest = new()
            {
                DishName = "Овсяная тарелка с яблоком",
                MealType = "Завтрак",
                IncludeProducts = "овсянка, яблоко, йогурт",
                Calories = 430,
                Proteins = 18,
                Fats = 11,
                Carbs = 62,
                Fiber = 8,
                Portions = 1,
                CookingTimeMinutes = 12
            };

            RecipeGenerationRequest dinnerRequest = new()
            {
                DishName = "Рис с курицей и овощами",
                MealType = "Обед",
                IncludeProducts = "курица, рис, морковь, зелень",
                Calories = 640,
                Proteins = 42,
                Fats = 16,
                Carbs = 78,
                Fiber = 9,
                Portions = 2,
                CookingTimeMinutes = 35
            };

            return new List<CommunityRecipePost>
            {
                new()
                {
                    Id = -1,
                    UserId = 0,
                    AuthorNickname = "delvian_demo",
                    PostText = "Демо-рецепт доступен без сервера.",
                    CreatedAt = DateTime.UtcNow.AddHours(-2),
                    Likes = 4,
                    Views = 18,
                    Recipe = GenerateRecipe(breakfastRequest).Recipe
                },
                new()
                {
                    Id = -2,
                    UserId = 0,
                    AuthorNickname = "delvian_demo",
                    PostText = "Еще один локальный пример для проверки ленты.",
                    CreatedAt = DateTime.UtcNow.AddHours(-5),
                    Likes = 7,
                    Views = 31,
                    Recipe = GenerateRecipe(dinnerRequest).Recipe
                }
            };
        }

        private static bool MatchesFilter(GeneratedRecipe recipe, RecipeFeedFilter filter)
        {
            if (!IsAny(filter.MealType) && !recipe.MealType.Contains(filter.MealType, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (filter.MaxCalories > 0 && recipe.Calories > filter.MaxCalories)
            {
                return false;
            }

            if (filter.MinProtein > 0 && recipe.Proteins < filter.MinProtein)
            {
                return false;
            }

            if (filter.MaxFats > 0 && recipe.Fats > filter.MaxFats)
            {
                return false;
            }

            if (filter.MaxCarbs > 0 && recipe.Carbs > filter.MaxCarbs)
            {
                return false;
            }

            if (filter.MinFiber > 0 && recipe.Fiber < filter.MinFiber)
            {
                return false;
            }

            if (filter.MinPortions > 0 && recipe.Portions < filter.MinPortions)
            {
                return false;
            }

            if (filter.MaxCookingTime > 0 && recipe.CookingTimeMinutes > filter.MaxCookingTime)
            {
                return false;
            }

            if (filter.MinSatiety > 0 && recipe.SatietyIndex < filter.MinSatiety)
            {
                return false;
            }

            if (!IsAny(filter.Workout) && !recipe.Workout.Contains(filter.Workout, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            string searchable = $"{recipe.Title} {recipe.Description} {string.Join(' ', recipe.Ingredients)}";
            if (!string.IsNullOrWhiteSpace(filter.IncludeProduct) &&
                !searchable.Contains(filter.IncludeProduct.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(filter.ExcludeProduct) &&
                searchable.Contains(filter.ExcludeProduct.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return true;
        }

        private static bool IsAny(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ||
                   value.Equals("Любой", StringComparison.OrdinalIgnoreCase) ||
                   value.Equals("Любая", StringComparison.OrdinalIgnoreCase);
        }

        private static List<string> BuildIngredientList(RecipeGenerationRequest request)
        {
            List<string> ingredients = new();
            ingredients.AddRange(SplitTerms(request.IncludeProducts));
            ingredients.AddRange(request.FridgeProducts);

            if (ingredients.Count == 0)
            {
                ingredients.AddRange(new[] { "курица", "рис", "морковь", "зелень" });
            }

            return ingredients
                .Select(NormalizeIngredient)
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(8)
                .ToList();
        }

        private static IEnumerable<string> SplitTerms(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return Array.Empty<string>();
            }

            return raw
                .Split(new[] { ',', ';', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Distinct(StringComparer.OrdinalIgnoreCase);
        }

        private static string NormalizeIngredient(string raw)
        {
            string value = raw.Trim();
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            bool hasAmount = value.Any(char.IsDigit) || value.Contains(" г", StringComparison.OrdinalIgnoreCase);
            return hasAmount ? value : $"{value} — по вкусу";
        }

        private static List<string> BuildSteps(string title, IReadOnlyList<string> ingredients, int cookingTime)
        {
            string ingredientLine = ingredients.Count == 0
                ? "основные продукты"
                : string.Join(", ", ingredients.Select(StripAmount).Take(5));

            int simmerMinutes = Math.Max(8, cookingTime / 2);
            return new List<string>
            {
                $"Подготовьте ингредиенты: {ingredientLine}.",
                "Нарежьте продукты одинаковыми кусочками, чтобы они приготовились равномерно.",
                $"Готовьте основу блюда «{title}» на среднем огне примерно {simmerMinutes} минут.",
                "Проверьте соль и специи, затем дайте блюду постоять 3 минуты перед подачей.",
                "Подавайте теплым, при желании добавьте свежую зелень."
            };
        }

        private static string BuildTitle(RecipeGenerationRequest request, string heroIngredient)
        {
            string mealType = string.IsNullOrWhiteSpace(request.MealType) || IsAny(request.MealType)
                ? "тестовое блюдо"
                : request.MealType.Trim().ToLowerInvariant();

            return $"{mealType} с {heroIngredient}";
        }

        private static string StripAmount(string value)
        {
            int dashIndex = value.IndexOf('—');
            return dashIndex > 0 ? value[..dashIndex].Trim() : value.Trim();
        }

        private static string BuildNickname(string login)
        {
            string source = login.Contains('@')
                ? login[..login.IndexOf('@')]
                : login;

            string nickname = new string(source
                .Where(ch => char.IsLetterOrDigit(ch) || ch == '_')
                .Take(20)
                .ToArray());

            return nickname.Length >= 3 ? nickname : "offline_tester";
        }

        private static int NextLocalId(IEnumerable<int> ids)
        {
            int max = ids.Where(id => id > 0).DefaultIfEmpty(0).Max();
            return max + 1;
        }
    }
}
