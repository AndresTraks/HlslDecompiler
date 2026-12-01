struct Inner
{
	float4 tint;
};

struct Settings
{
	Inner inner;
	int4 counts;
};

tbuffer Data : register(t0)
{
	float4 first;
	Settings settings;
};

float4 main(float4 v : V) : SV_Target
{
	return v * settings.inner.tint + (float4)(settings.counts) + first;
}
