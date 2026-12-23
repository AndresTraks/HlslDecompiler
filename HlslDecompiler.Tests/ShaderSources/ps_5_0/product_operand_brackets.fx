float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float2 t0 = 1 - texcoord;
	float2 t1 = t0 * t0 * texcoord;
	float t2 = 3 * t1.y;
	return float4(3 * t1.x * t2, texcoord.x * texcoord.x * texcoord.x * t2, 3 * t1.x, texcoord.y);
}
