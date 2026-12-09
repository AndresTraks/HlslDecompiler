float4 main(float3 texcoord : TEXCOORD) : COLOR
{
	float t0 = 0;
	if (texcoord.z > 0) {
		t0 = 2 * texcoord.x;
	}
	if (texcoord.z <= 0) {
		t0 = 3 * texcoord.y;
	}
	return t0 * texcoord.xyzz;
}
