float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = -step(0, texcoord) * step(texcoord, 0) + 1;
	float2 t1 = max(t0.xy, t0.zw);
	float t2 = max(t1.x, t1.y) == 0 ? 0 : 0.5;
	float2 t3 = max(-t0.xy, -t0.zw);
	float t4 = max(t3.x, t3.y);
	return t4 == 0 ? t2 : 1;
}
