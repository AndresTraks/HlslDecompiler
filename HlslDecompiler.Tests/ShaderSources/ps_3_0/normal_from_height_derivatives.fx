float scale;
sampler2D tex;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float t0 = tex2D(tex, texcoord).x;
	float3 t1 = normalize(float3(-ddx(t0) * scale, -ddy(t0) * scale, 1));
	return float4(0.5 * t1 + 0.5, 1);
}
