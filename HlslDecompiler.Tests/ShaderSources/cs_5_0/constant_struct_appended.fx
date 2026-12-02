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
	Particle t0;
	t0.color = seed.color;
	spawned.Append(t0);
}
