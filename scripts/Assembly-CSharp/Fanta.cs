public class Fanta : InteractableObject
{
	public FPSInteractions player;

	public override void Interact()
	{
		base.Interact();
		if (player.fantas == 0)
		{
			NarrationLine[] lines = new NarrationLine[1]
			{
				new NarrationLine("Yes! That should do. Throw this in him to neutralize him for a moment, you can use this time to run for help. I remember gas station nearby, give it a run?", 0f)
			};
			player.StartNarrationSequence(lines);
			player.newQuest("Seek help at the gas station");
		}
		player.fantas++;
		player.countFanta();
		base.gameObject.SetActive(false);
	}
}
