float cells;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float3 color : COLOR;
};

float4 main(PS_IN i) : COLOR
{
	float2 t0 = (i.texcoord - 0.5) * cells;
	float2 t1 = trunc(t0);
	float t2 = 2 * frac(0.5 * (t1.y + t1.x));
	float2 t3 = trunc(0.5 * t0);
	return float4(t2 * i.color, sign(t0.x) * (t3.y * (0.5 * t0.x - t3.x)));
}
