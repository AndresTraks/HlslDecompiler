float4 bounds;
sampler2D t;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float2 vpos : VPOS;
};

float4 main(PS_IN i) : COLOR
{
	if (any(i.vpos < bounds.xy)) discard;
	float2 t0 = floor(0.125 * i.vpos);
	float t1 = fmod(0.5 * (t0.x + t0.y), 1) + 0.5;
	return t1 * tex2D(t, i.texcoord);
}
