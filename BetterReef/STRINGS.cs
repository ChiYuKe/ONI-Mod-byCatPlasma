namespace BetterReef;

public static class STRINGS
{
    public static class UI
    {
        public static class BUILDINGEFFECTS
        {
            public static class TIDAL_SPRING
            {
                public static LocString TIDAL_NOM_INRATE = "吸入速率：{RATE}（近似值）";
                public static LocString TIDAL_INRATE =
                    "吸入速率：{MIN}-{MAX}\n平均吸入：{AVG}（近似值）";
                public static LocString TIDAL_CUR_INRATE = "当前吸入速率：{RATE}";

                public static LocString TIDAL_NOM_EXRATE = "喷出速率：{RATE}（近似值）";
                public static LocString TIDAL_EXRATE =
                    "喷出速率：{MIN}-{MAX}\n平均喷出：{AVG}（近似值）";
                public static LocString TIDAL_CUR_EXRATE = "当前喷出速率：{RATE}";

                public static LocString TIDAL_MAX_STORAGE = "存储容量：{CAPACITY}格";
                public static LocString TIDAL_RMN_STORAGE = "剩余容量：{CAPACITY}格";

                public static LocString TIDAL_NOM_GEN = "Peak Power Generation: {0}";
                public static LocString TIDAL_MAX_GEN = "Peak Power Generation: {0}";
                public static LocString TIDAL_MIN_GEN = "Peak Power Generation: {0}";
                public static LocString TIDAL_AVG_GEN = "Average Power Generation: {0}";

                public static class TOOLTIP
                {
                    // "Inhales "
                    // + global::STRINGS.UI.PRE_KEYWORD  + "Liquid" + global::STRINGS.UI.PST_KEYWORD
                    // + " at a rate based on "
                    // + global::STRINGS.UI.PRE_KEYWORD + "Full-Cell Mass" + global::STRINGS.UI.PST_KEYWORD
                    // + " of "
                    // + global::STRINGS.UI.PRE_KEYWORD + "Inhaled Liquid" + global::STRINGS.UI.PST_KEYWORD;
                    public static LocString TIDAL_SHARED_INRATE_TOOLTIP = string.Concat(
                        "基于",
                        global::STRINGS.UI.FormatAsLink("液体", "LIQUIDS"),
                        "的",
                        global::STRINGS.UI.PRE_KEYWORD,
                        "满格质量",
                        global::STRINGS.UI.PST_KEYWORD,
                        "确定吸入速率"
                    );

                    // "Inhaling "
                    // + global::STRINGS.UI.FormatAsLink("Water", "WATER")
                    // + " at a rate of <style=\"consumed\">{RATE}</style>";
                    public static LocString TIDAL_NOM_INRATE_TOOLTIP = string.Concat(
                        "吸入",
                        global::STRINGS.UI.FormatAsLink("水", "WATER"),
                        "时速率为<style=\"consumed\">{RATE}</style>"
                    );

                    // "Inhaling "
                    // + global::STRINGS.UI.FormatAsLink("Water", "WATER")
                    // + " at a rate range of <style=\"consumed\">{MIN}-{MAX}</style>"
                    // + "\n"
                    // + "Average rate is <style=\"consumed\">{AVG}</style>";
                    public static LocString TIDAL_INRATE_TOOLTIP = string.Concat(
                        "吸入",
                        global::STRINGS.UI.FormatAsLink("水", "WATER"),
                        "时速率为<style=\"consumed\">{MIN}-{MAX}</style>",
                        "\n",
                        "均值为<style=\"consumed\">{AVG}</style>"
                    );

                    public static LocString TIDAL_CUR_INRATE_TOOLTIP =
                        "当前正以{RATE}吸入{ELEMENT}";
                    public static LocString TIDAL_CUR_NO_INRATE_TOOLTIP = "当前未吸入液体";

                    // "Exhales "
                    // + global::STRINGS.UI.PRE_KEYWORD  + "Liquid" + global::STRINGS.UI.PST_KEYWORD
                    // + " at a rate based on "
                    // + global::STRINGS.UI.PRE_KEYWORD + "Full-Cell Mass" + global::STRINGS.UI.PST_KEYWORD
                    // + " of "
                    // + global::STRINGS.UI.PRE_KEYWORD + "Exhaled Liquid" + global::STRINGS.UI.PST_KEYWORD;
                    public static LocString TIDAL_SHARED_EXRATE_TOOLTIP = string.Concat(
                        "基于",
                        global::STRINGS.UI.FormatAsLink("液体", "LIQUIDS"),
                        "的",
                        global::STRINGS.UI.PRE_KEYWORD,
                        "满格质量",
                        global::STRINGS.UI.PST_KEYWORD,
                        "确定喷出速率"
                    );

                    // "Exhaling "
                    // + global::STRINGS.UI.FormatAsLink("Water", "WATER")
                    // + " at a rate of <style=\"consumed\">{RATE}</style>";
                    public static LocString TIDAL_NOM_EXRATE_TOOLTIP = string.Concat(
                        "喷出",
                        global::STRINGS.UI.FormatAsLink("水", "WATER"),
                        "时速率为<style=\"consumed\">{RATE}</style>"
                    );

                    // "Exhaling "
                    // + global::STRINGS.UI.FormatAsLink("Water", "WATER")
                    // + " at a rate range of <style=\"consumed\">{MIN}-{MAX}</style>"
                    // + "\n"
                    // + "Average rate is <style=\"consumed\">{AVG}</style>";
                    public static LocString TIDAL_EXRATE_TOOLTIP = string.Concat(
                        "喷出",
                        global::STRINGS.UI.FormatAsLink("水", "WATER"),
                        "时速率为<style=\"consumed\">{MIN}-{MAX}</style>",
                        "\n",
                        "均值为<style=\"consumed\">{AVG}</style>"
                    );

                    public static LocString TIDAL_CUR_EXRATE_TOOLTIP =
                        "当前正以{RATE}喷出{ELEMENT}";
                    public static LocString TIDAL_CUR_NO_EXRATE_TOOLTIP = "当前未喷出液体";

                    // 内部容量最大为xxx格
                    // "Storage Capacity: "
                    // + global::STRINGS.UI.PRE_KEYWORD
                    // + "{CAPACITY} Cells"
                    // + global::STRINGS.UI.PST_KEYWORD
                    // + "\n\n"
                    // + "Storage capacity is based on "
                    // + global::STRINGS.UI.PRE_KEYWORD
                    // + "Volume"
                    // + global::STRINGS.UI.PST_KEYWORD
                    // + "\n"
                    // + "When used entirely for storing "
                    // + global::STRINGS.UI.FormatAsLink("Water", "WATER")
                    // + ", It can store <style=\"consumed\">{MASS}</style>";
                    public static LocString TIDAL_MAX_STORAGE_TOOLTIP = string.Concat(
                        "存储容量：",
                        global::STRINGS.UI.PRE_KEYWORD,
                        "{CAPACITY}格",
                        global::STRINGS.UI.PST_KEYWORD,
                        "\n",
                        "\n",
                        "存储容量基于",
                        global::STRINGS.UI.PRE_KEYWORD,
                        "体积",
                        global::STRINGS.UI.PST_KEYWORD,
                        "计算",
                        "\n",
                        "当内部全部存储",
                        global::STRINGS.UI.FormatAsLink("水", "WATER"),
                        "时最大质量为<style=\"consumed\">{MASS}</style>"
                    );

                    public static LocString TIDAL_RMN_STORAGE_TOOLTIP = "它还可以吸多少？";
                }
            }

            public static class UWATERVENT
            {
                public static LocString UWATERVENT_CANDS = "候选元素，当前堆积：{ELEMENT}";
                public static LocString UWATERVENT_CURR =
                    "将在{Time Left}后产生{Temperature}{Element}";
                public static LocString UWATERVENT_HOTSOLID =
                    "<color=orange>高温</color> — 堆积物温度较高";
                public static LocString UWATERVENT_VERYHOTSOLID =
                    "<color=red>极高温</color> — 堆积物温度极高";

                public static LocString UWATERVENT_BUILDUP_HEAD_ELEMENT = "堆积元素";
                public static LocString UWATERVENT_BUILDUP_HEAD_MASS = "堆积质量";
                public static LocString UWATERVENT_BUILDUP_HEAD_CYCLE = "堆积时间";
            }

            public static class UWATER_DRILL
            {
                public static LocString UNDERWATERVENT_DRILL_DURATION = "钻探时间：{0}";
                public static LocString UNDERWATERVENT_DIAMOND_CONSUMPTION = "{ELEMENT}：{RATE}";

                public static class TOOLTIP
                {
                    public static LocString UNDERWATERVENT_DRILL_DURATION_TOOLTIP =
                        global::STRINGS.UI.FormatAsLink("海洋钻机", "UNDERWATERVENTDRILL")
                        + "将花费{TIME}钻探";

                    // "This material is "
                    // + global::STRINGS.UI.PRE_KEYWORD
                    // + "dragging out the job"
                    // + global::STRINGS.UI.PST_KEYWORD
                    // + ". Perhaps a different material would speed things up.";
                    public static LocString UNDERWATERVENT_DRILL_DURATION_LONG = string.Concat(
                        "当前材料",
                        global::STRINGS.UI.PRE_KEYWORD,
                        "拉长",
                        global::STRINGS.UI.PST_KEYWORD,
                        "了钻探时间，也许换一种材料会更快一点"
                    );

                    // "This building requires "
                    // + global::STRINGS.UI.PRE_KEYWORD
                    // + "{ELEMENT}"
                    // + global::STRINGS.UI.PST_KEYWORD
                    // + " to operate, consuming it at a rate of <style=\'consumed\'>{RATE}</style> while in use";
                    public static LocString UNDERWATERVENT_DIAMOND_CONSUMPTION_TOOLTIP =
                        string.Concat(
                            global::STRINGS.UI.FormatAsLink("海洋钻机", "UNDERWATERVENTDRILL"),
                            "工作时消耗<style=\'consumed\'>{RATE}</style>{ELEMENT}"
                        );

                    // "This material is "
                    // + global::STRINGS.UI.PRE_KEYWORD
                    // + "burning through supplies"
                    // + global::STRINGS.UI.PST_KEYWORD
                    // + ". Perhaps a more efficient material would help.";
                    public static LocString UNDERWATERVENT_DIAMOND_CONSUMPTION_LARGE =
                        string.Concat(
                            "当前材料消耗量",
                            global::STRINGS.UI.PRE_KEYWORD,
                            "过大",
                            global::STRINGS.UI.PST_KEYWORD,
                            "，也许换一种材料会更省一点"
                        );
                }
            }
        }

        public static class BUILDINGSELECTORS
        {
            public static class REEF_GENERATOR
            {
                public static LocString TITLE = "涡轮部件";
                public static LocString HUB = "转子";
                public static LocString BLADE = "扇叶";
                public static LocString CASING = "外壳";

                public static LocString EFFECT_TITLE = "效果预览";
            }
        }
    }

    public static class MISC
    {
        public static class STATUSITEMS
        {
            public static class UNDERWATERVENTBUILDUPPROGRESS
            {
                public static LocString NAME = "{ELEMENT}堆积： {PERCENTAGE}";

                // string.Concat(
                //     "This geyser will become blocked when ",
                //     global::STRINGS.UI.PRE_KEYWORD,
                //     "{ELEMENT}",
                //     global::STRINGS.UI.PST_KEYWORD,
                //     " build-up reaches 100%\n\nIt can be unblocked by building a ",
                //     global::STRINGS.UI.PRE_KEYWORD,
                //     "Marine Drill",
                //     global::STRINGS.UI.PST_KEYWORD,
                //     " on top of the vent"
                // );
                public static LocString TOOLTIP = string.Concat(
                    "当",
                    global::STRINGS.UI.PRE_KEYWORD,
                    "{ELEMENT}",
                    global::STRINGS.UI.PST_KEYWORD,
                    "堆积达到100%时，这个间歇泉会被阻挡\n",
                    "\n",
                    "可以在喷孔上建造",
                    global::STRINGS.UI.PRE_KEYWORD,
                    "海洋钻机",
                    global::STRINGS.UI.PST_KEYWORD,
                    "进行疏通"
                );
            }

            public static class UNDERWATERVENTBLOCKED
            {
                // string.Concat(
                //     "This geyser is blocked by ",
                // global::STRINGS.UI.PRE_KEYWORD,
                // "{ELEMENT}",
                // global::STRINGS.UI.PST_KEYWORD,
                // " build-up\n\nIt will resume function when unblocked by a ",
                // global::STRINGS.UI.PRE_KEYWORD,
                // "Marine Drill",
                // global::STRINGS.UI.PST_KEYWORD
                // );
                public static LocString TOOLTIP = string.Concat(
                    "这个间歇泉被",
                    global::STRINGS.UI.PRE_KEYWORD,
                    "{ELEMENT}",
                    global::STRINGS.UI.PST_KEYWORD,
                    "堆积阻挡\n",
                    "\n",
                    "在由",
                    global::STRINGS.UI.PRE_KEYWORD,
                    "Marine Drill",
                    global::STRINGS.UI.PST_KEYWORD,
                    "疏通后恢复运作"
                );
            }
        }
    }

    public static class CREATURES
    {
        public static class SPECIES
        {
            public static class GEYSER
            {
                public static class SMALLREEFGEYSER
                {
                    // 一种水泉，定期喷出从环境抽取的高压液体。\n\n潮汐涨落似乎自有规律，而观测记录表明，这种规律也会周期性地改变。
                    // "Its tidal rise and fall appears to follow a "
                    // + global::STRINGS.UI.PRE_KEYWORD
                    // + "rhythm"
                    // + global::STRINGS.UI.PST_KEYWORD
                    // + ", though logged observations suggest that rhythm is itself subject to periodic "
                    // + global::STRINGS.UI.PRE_KEYWORD
                    // + "change"
                    // + global::STRINGS.UI.PST_KEYWORD
                    // + ".";
                    public static LocString DESC = string.Concat(
                        "潮汐涨落似乎自有",
                        global::STRINGS.UI.PRE_KEYWORD,
                        "规律",
                        global::STRINGS.UI.PST_KEYWORD,
                        "，而观测记录表明这种规律也会",
                        global::STRINGS.UI.PRE_KEYWORD,
                        "周期性改变",
                        global::STRINGS.UI.PST_KEYWORD,
                        "。"
                    );
                }

                public static class UNDERWATERVENT
                {
                    public static class TYPE
                    {
                        public static LocString RAD = "放射裂隙";
                        public static LocString MAGMA = "地幔裂隙";
                        public static LocString METAL_SULFUR = "金属硫化物裂隙";
                        public static LocString METHANE = "天然气裂隙";
                        public static LocString SOUR = "酸气裂隙";
                        public static LocString CRUDE = "原料气裂隙";
                        public static LocString MERCURY = "热汞裂隙";
                        public static LocString NB_FE = "铌铁裂隙";
                        public static LocString VOLCANO = "火山硫质裂隙";
                        public static LocString CARBON = "碳酸裂隙";
                        public static LocString CHLORIDE = "氯化物裂隙";
                        public static LocString NI_H = "镍氢裂隙";
                        public static LocString AMMONIA = "富氨裂隙";
                    }

                    // "A subaquatic fissure that allows high-pressure "
                    // + global::STRINGS.UI.FormatAsLink("Gas", "ELEMENTS_GAS")
                    // + " to escape from the planet's crust."
                    // + "\n\n"
                    // + "Blockages caused by built-up "
                    // + global::STRINGS.UI.FormatAsLink("Solid", "ELEMENTS_SOLID")
                    // + " can be removed using a "
                    // + global::STRINGS.UI.FormatAsLink("Marine Drill", "UNDERWATERVENTDRILL")
                    // + "."
                    // + "\n\n"
                    // + "The sediment around the fissure is rich in minerals."
                    // + "\n"
                    // + "There's no telling which materials will build up in this fissure after each eruption.";
                    public static LocString DESC = string.Concat(
                        "一道水下裂隙，允许高压",
                        global::STRINGS.UI.FormatAsLink("气体", "ELEMENT_GAS"),
                        "从星球地壳中逸出。\n",
                        "\n",
                        "由",
                        global::STRINGS.UI.FormatAsLink("固体", "ELEMENTS_SOLID"),
                        "堆积引起的堵塞可使用",
                        global::STRINGS.UI.FormatAsLink("海洋钻机", "UNDERWATERVENTDRILL"),
                        "移除。\n",
                        "\n",
                        "裂隙周围的沉积层中矿物颇为丰富，没人说得准这处热气裂隙每次喷发后会堆积哪些物质。"
                    );
                }
            }
        }
    }

    public static class BUILDINGS
    {
        public static class PREFABS
        {
            public static class UWATER_DRILL
            {
                public static class OPTION_TOOLTIPS
                {
                    public static LocString UNI = "钻探效率：{DRILL}\n材料利用率：{CONSUME}";
                }
            }
        }
    }

    public static class CONFIG
    {
        public static LocString TITLE = "启用周期性潮汐";
    }
}
