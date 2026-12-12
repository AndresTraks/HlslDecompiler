float lineWidth;
float4 color;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : SV_Target
{
	float t0 = fwidth(i.texcoord1);
	float2 t1 = abs(frac(i.texcoord - 0.5) - 0.5) / fwidth(i.texcoord);
	float t2 = 1 - saturate(min(t1.y, t1.x) - lineWidth);
	return float4(t2, t2, t2, smoothstep(0, 1, 1 / (2 * t0) * (t0 + i.texcoord1))) * color;
}
