struct Particle
{
	float4 color;
};

float scale;
Particle seed;

AppendStructuredBuffer<Particle> spawned : register(u0);

[numthreads(1, 1, 1)]
void main()
{
	Particle appended0;
	appended0.color = seed.color.xyzw;
	spawned.Append(appended0);
}
