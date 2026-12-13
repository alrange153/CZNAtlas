using System.IO;
using System.Linq;

partial class Atlas
{
    void ValidateCatalog()
    {
        if (catalog.heroes.Length < 3 || gear.Count == 0)
            throw new InvalidDataException("请提供至少三名角色和一件装备。");
        if (cards.Count != catalog.entries.Length ||
            forms.Count != catalog.entries.Sum(card => card.forms.Length))
            throw new InvalidDataException("卡牌或形态 ID 重复。");

        foreach (var hero in catalog.heroes)
        {
            if (hero.main.Length != 8 || !elements.ContainsKey(hero.element) ||
                hero.main.Any(key => !cards.ContainsKey(key) || cards[key].who != hero.id))
                throw new InvalidDataException("角色属性或核心牌组有误 " + hero.id);
        }

        foreach (var item in gear.Values)
            if (item.slot < 0 || item.slot > 2)
                throw new InvalidDataException("装备槽位有误 " + item.id);

        foreach (var card in cards.Values)
        {
            if (card.forms.Length == 0 || card.forms[0].id != card.id)
                throw new InvalidDataException("原卡与首个形态 ID 不匹配 " + card.id);
            foreach (var variant in card.forms)
                if (variant.r < 0 || variant.r >= catalog.rules.Length ||
                    catalog.rules[variant.r].Any(id => !sparks.ContainsKey(id)))
                    throw new InvalidDataException("神闪规则有误 " + variant.id);
        }
    }
}
