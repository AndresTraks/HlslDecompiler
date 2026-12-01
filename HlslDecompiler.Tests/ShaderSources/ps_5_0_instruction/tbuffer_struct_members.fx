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
	float4 o;

	int4 r0;
	float4 r1;
	r0 = asint(settings.counts);
	r0 = asint((float4)r0);
	r1 = settings.inner.tint;
	r0 = asint(v * r1 + asfloat(r0));
	r1 = first;
	o = asfloat(r0) + r1;

	return o;
}
