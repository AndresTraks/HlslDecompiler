float4 main(float3 texcoord : TEXCOORD) : COLOR
{
	float t0 = texcoord.x * texcoord.y * texcoord.z;
	return float4(-abs(t0), t0, 1, 2);
}
