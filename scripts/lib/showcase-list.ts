// Everything that the web page and the README show. `bun run showcase` makes these files again from the real game.
//
// A new feature of the page is one new entry. The game runs in a town, a robot does the `steps` (see
// src/Game/Play/Robot.cs), and Godot writes a video with a fixed step for each picture. A picture is the last moment of
// that video. A loop is its last `seconds`, and its end fades into its start.

export interface Item {
  readonly name: string;
  readonly kind: "picture" | "loop" | "trailer";
  /** The options of the game: the scene, the hour and the season. AGENTS.md explains them. */
  readonly options: readonly string[];
  /** What the robot does: it goes to the view and waits for the right moment. */
  readonly steps: readonly string[];
  /** A second program plays in the same city. These are its options and its steps. */
  readonly guest?: { readonly options: readonly string[]; readonly steps: readonly string[] };
  /** The width of the picture, or of the first picture of a video. */
  readonly width: number;
  /** The quality of a picture, from 0 to 100. */
  readonly quality: number;
  /** The largest weight of a picture, in kilobytes. */
  readonly mostKilobytes: number;
  /** For a loop or a trailer. `rate` is in kilobits for each second. */
  readonly video?: { readonly seconds: number; readonly rate: number; readonly mostKilobytes: number };
  /** One file for each language, such as `citizen-en.webp`. Only these show the panels and their words. */
  readonly languages?: readonly string[];
  /** Makes `share.jpg` too, for a link in a chat. */
  readonly isShared?: boolean;
}

const town = ["--scene=town", "--citizens=100", "--play-for=60"];
const picture = { kind: "picture", width: 1280, quality: 78, mostKilobytes: 200 } as const;
const loop = { kind: "loop", width: 1280, quality: 74, mostKilobytes: 200 } as const;

export const showcase: readonly Item[] = [
  {
    name: "trailer",
    kind: "trailer",
    // The trip of the benchmark. src/Play/Benchmark holds its places and hours.
    options: ["--benchmark=1"],
    steps: [],
    width: 1280,
    quality: 78,
    mostKilobytes: 200,
    video: { seconds: 60, rate: 1500, mostKilobytes: 14_000 },
  },
  {
    ...loop,
    name: "hero",
    options: [...town, "--time=18.8"],
    steps: ["view ground:14,14 62 75 16", "wait 11"],
    width: 1600,
    quality: 70,
    // The first view of the page stays under 1 MB.
    video: { seconds: 10, rate: 470, mostKilobytes: 650 },
    isShared: true,
  },
  {
    ...picture,
    name: "citizen",
    options: [...town, "--time=16.5", "--look=-8,2,24,40,24"],
    steps: ["wait 7", "move carrier:Grain", "click carrier:Grain", "expect some:1", "wait 0.4"],
    width: 1400,
    quality: 66,
    languages: ["en", "es"],
  },
  {
    ...picture,
    name: "grave",
    // The oldest people die at the end, so their graves tell what they did in the city.
    options: ["--scene=town", "--citizens=60", "--deaths=8", "--play-for=250", "--time=16.5"],
    steps: ["until meets:grave 60", "view grave 13 25 27", "wait 1", "click grave", "wait 1"],
    width: 1400,
    quality: 66,
    languages: ["en", "es"],
  },
  {
    ...loop,
    name: "body",
    options: [...town, "--time=16.8"],
    // A person takes a log and goes to the south end of the street. Then they carry it back, first with the camera behind
    // them and then through their eyes.
    steps: [
      "wait 1",
      "view ground:0,8 30 0 50",
      "click free-hands",
      "key T",
      "expect leading",
      "wait 1.2",
      "walk door:Store 0.5",
      "choose Take:Wood",
      "key E",
      "wait 1.5",
      "expect hands:Wood",
      "walk ground:0.7,22 0.6",
      "aim ground:0.7,-8",
      "wait 0.5",
      "hold W 8.9 V 2.8",
      "expect first-person",
    ],
    video: { seconds: 8, rate: 1500, mostKilobytes: 1700 },
  },
  {
    ...loop,
    name: "family",
    // The night of the first winter.
    options: ["--play-for=2195"],
    steps: ["until together:5 100", "view family 6.2 120 50", "wait 13"],
    video: { seconds: 7, rate: 800, mostKilobytes: 900 },
  },
  {
    ...picture,
    name: "market",
    // A right click sends the people of the south to the market, so it is full whatever the rules did before.
    options: ["--scene=town", "--citizens=80", "--seed=1", "--play-for=884", "--time=16"],
    steps: [
      "view ground:22,24 75 0 62",
      "wait 0.5",
      "drag ground:0,0 ground:50,38",
      "frames 3",
      "right Market",
      "key Esc",
      "speed 12",
      "wait 4",
      "speed 1",
      "view Market 15 25 40",
      // Else a ring around the market shows that the mouse is on it.
      "move 40,300",
      "wait 7",
    ],
  },
  {
    ...loop,
    name: "carry",
    options: ["--scene=village", "--citizens=24", "--play-for=130", "--time=16"],
    // People bring the last stones, and then the walls rise.
    steps: ["until doing:Build 60", "view Mill 14 115 30", "wait 35"],
    video: { seconds: 9, rate: 1000, mostKilobytes: 1300 },
  },
  {
    ...loop,
    name: "day",
    // All works are ready by now, so no ring of light takes the eye away from the day.
    options: ["--scene=village", "--citizens=14", "--play-for=900", "--time=5", "--day-length=16"],
    steps: ["view ground:-2,2 40 35 24", "wait 12"],
    video: { seconds: 12, rate: 900, mostKilobytes: 1450 },
  },
  {
    ...loop,
    name: "land",
    options: ["--life=now", "--time=8.5"],
    // The deer come to the wood that the camera sees, and they run away from a camera that is too near.
    steps: ["view ground:-60,40 50 90 35", "wait 4", "view deer 27 90 13", "wait 11"],
    video: { seconds: 9, rate: 1000, mostKilobytes: 1300 },
  },
  {
    ...picture,
    name: "together",
    options: [...town, "--time=17", "--look=-8,2,34,40,26", "--shared=yes", "--player=Livia"],
    steps: ["until players:2 240", "wait 1", "click person:3", "wait 2.6"],
    guest: {
      options: ["--menu=1", "--player=Marcus"],
      steps: ["click menu.together", "until cities:1 120", "click together.join-row", "reload", "wait 300"],
    },
    width: 1400,
    quality: 66,
    languages: ["en", "es"],
  },
  {
    ...picture,
    name: "lands",
    // The page of a new game. The large map and its marks need a moment.
    options: ["--menu=1", "--time=16"],
    steps: [
      "click menu.new",
      "wait 2",
      "click menu.setup.neighbors.next",
      "click menu.setup.neighbors.next",
      // In the fog, the map does not tell where the neighbors start.
      "wheel -8",
      "wait 0.3",
      "click setup.more",
      "wait 0.3",
      "click menu.setup.sight.next",
      "wheel 20",
      "click menu.place.athens",
      "wait 4",
    ],
    width: 1400,
    quality: 72,
    languages: ["en", "es"],
  },
  {
    ...picture,
    name: "neighbors",
    // More than one year, so the towns met each other. A longer time would win the game and show another page.
    options: ["--scene=town", "--citizens=60", "--neighbor=3", "--play-for=3600", "--time=16.5"],
    steps: [
      "wait 1",
      "key N",
      "wait 0.5",
      "click part:SeeCity",
      "wait 1.5",
      // The houses go to the right, beside the page.
      "hold A 0.45",
      "wait 0.6",
      "key N",
      "wait 1",
    ],
    width: 1400,
    quality: 72,
    languages: ["en", "es"],
  },
  {
    ...picture,
    name: "zones",
    // A quarry in the hand over the rich heart of a zone, so the ground shines and the plate says the speed.
    options: ["--time=16", "--neighbor=0", "--size=1280x720"],
    steps: ["wait 1", "key B", "key S", "view ground:256,152 100 20 46", "move ground:256,152", "wait 3"],
    width: 1400,
    languages: ["en", "es"],
  },
  {
    ...picture,
    name: "canal",
    // The village of a dry land. Its canal goes from the river to the field, and only the ground near the water is green.
    options: ["--map=alexandria", "--time=9.5", "--season=0.3"],
    steps: ["view ground:34,4 92 -62 34", "wait 2"],
  },
  {
    ...picture,
    name: "explore",
    // The paths and the river end where nobody was yet.
    options: ["--vision=explore", "--scene=village", "--play-for=60", "--time=16"],
    steps: ["view ground:4,-4 200 30 36", "wait 6"],
  },
  {
    ...loop,
    name: "neighbor",
    // The first messenger of the neighbor comes to the door of our store. A click opens the page with the answers, and she
    // stays there and looks at the people. The small window makes the words larger.
    options: ["--scene=town", "--citizens=60", "--play-for=60", "--time=16.8", "--size=1280x720"],
    steps: [
      "speed 40",
      "until coming:30 200",
      "speed 1",
      "view ground:-1,1 17 -50 26",
      "until messenger:Greet 40",
      "move messenger",
      "click messenger",
      // Else a ring around the store shows that the mouse is on it.
      "move 700,660",
      "expect part:AnswerWelcome",
      "wait 5",
    ],
    video: { seconds: 9, rate: 1000, mostKilobytes: 1300 },
    languages: ["en", "es"],
  },
  {
    ...picture,
    name: "defend",
    // Two people fight with the rules of the game, and one of them holds up the shield.
    options: ["--duel=Fight", "--time=17.2", "--size=1280x720"],
    steps: ["wait 2.7"],
  },
  {
    ...picture,
    name: "wish",
    // The first wish of the town, just after its goals.
    options: ["--scene=town", "--play-for=500", "--time=11"],
    steps: ["click part:HintSkip", "until wishes:3 60", "click part:Wish0", "expect wish:1", "wait 2.5"],
    width: 1400,
    quality: 66,
    languages: ["en", "es"],
  },
  {
    ...picture,
    name: "achievements",
    options: [...town.slice(0, 2), "--play-for=1500", "--time=16.5", "--look=-8,2,40,40,24"],
    steps: ["wait 1", "key Esc", "click menu.achievements", "wait 0.5"],
    width: 1400,
    languages: ["en", "es"],
  },
  {
    ...picture,
    name: "life",
    // One year, so the charts have a harvest and a winter.
    options: [...town.slice(0, 2), "--play-for=2500", "--time=16.5", "--look=-8,2,40,40,24"],
    steps: ["wait 1", "key L", "click part:LifeFood", "click part:TimeYear", "wait 1"],
    width: 1400,
    languages: ["en", "es"],
  },
  {
    ...picture,
    name: "knowledge",
    // A young city that works, so the page has known pieces, half learned ones and a wish.
    options: [
      "--scene=hamlet",
      "--citizens=30",
      "--knows=Mortar,Millstones,Wedges",
      "--play-for=600",
      "--time=16.5",
      "--size=1280x720",
    ],
    steps: [
      "wait 1",
      "key K",
      "wait 0.5",
      "click part:PieceBricks",
      "expect piece:Bricks",
      "wait 0.5",
      "click part:Wish",
      "move 1100,400",
      // The words about the music key go away.
      "wait 5",
      "expect study:Bricks",
    ],
    width: 1400,
    languages: ["en", "es"],
  },
  {
    ...picture,
    name: "flock",
    // The second day, when the sheep eat on the free grass and the shepherd watches them.
    options: [...town.slice(0, 2), "--play-for=715", "--time=16.8"],
    steps: ["wait 1", "view flock 10 130 18", "wait 2"],
    width: 1400,
  },
  {
    ...picture,
    name: "pets",
    // A Roman strokes the dog that follows her. The dog comes to the hand first.
    options: ["--scene=village", "--play-for=20", "--time=10"],
    steps: [
      "until pet:WatchDog:friend 60",
      "key Space",
      "view dog-friend 12 40 50",
      "wait 0.5",
      "click dog-friend",
      "key Space",
      "key T",
      "wait 2",
      "until pet:friend 60",
      "wait 3",
      "walk pet:friend 1.1",
      "aim pet:friend",
      "choose Pet",
      "key E",
      "until pet:Greet 8",
      "wait 1.6",
    ],
    width: 1400,
  },
  {
    ...picture,
    name: "autumn",
    options: [...town, "--time=17.6", "--season=0.62", "--look=-20,0,55,110,22"],
    steps: ["wait 3"],
  },
  {
    ...picture,
    name: "dawn",
    // The mist is strong at sunrise.
    options: ["--time=6.1", "--look=-10,-10,80,316,20"],
    steps: ["wait 3"],
  },
  {
    ...picture,
    name: "bakery",
    options: ["--scene=town", "--citizens=100", "--play-for=200", "--time=16.5"],
    steps: ["speed 4", "until doing:Bake 240", "speed 1", "view doing:Bake 17 20 46", "wait 1"],
  },
  {
    ...picture,
    name: "people",
    options: [...town, "--time=9.5", "--look=-8,4,13,40,17"],
    steps: ["wait 3"],
  },
  {
    ...picture,
    name: "night",
    options: [...town, "--time=21.8", "--look=0,0,50,20,32"],
    steps: ["wait 3"],
  },
  {
    ...picture,
    name: "winter",
    options: [...town, "--time=11", "--season=0.87", "--look=-10,-2,38,30,18"],
    steps: ["wait 3"],
  },
];

export interface Output {
  readonly file: string;
  readonly mostKilobytes: number;
}

/** The files of `site/media` that an entry makes. */
export function outputs(item: Item): Output[] {
  const { name, mostKilobytes } = item;
  const names = item.languages?.map((language) => `${name}-${language}`) ?? [name];
  return [
    ...names.map((id) => ({ file: `${id}.webp`, mostKilobytes })),
    ...names.flatMap((id) =>
      item.video === undefined ? [] : [{ file: `${id}.mp4`, mostKilobytes: item.video.mostKilobytes }],
    ),
    ...(item.isShared === true ? [{ file: "share.jpg", mostKilobytes: 250 }] : []),
  ];
}
