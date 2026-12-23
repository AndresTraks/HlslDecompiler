uint4 v;

float4 main() : SV_Target
{
	uint t0 = (((v.y << 8) & 0xff00) | (v.x & 255)) + ((v.z << 16) & 0xff0000) | (v.w << 24);
	return float4((float3)uint3(t0 & 255, (t0 >> int2(8, 16)) & 255), (float)(v.w & 255));
}
