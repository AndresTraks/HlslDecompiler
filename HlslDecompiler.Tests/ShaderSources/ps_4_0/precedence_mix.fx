struct PS_IN
{
	float4 texcoord : TEXCOORD;
	nointerpolation int4 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : SV_Target
{
	float t0 = i.texcoord.x + i.texcoord.y;
	return float4(i.texcoord.z * -t0 + (all(i.texcoord.xw < i.texcoord.yz) ? i.texcoord.x : i.texcoord.y), (i.texcoord.x > 0 ? i.texcoord.y > 0 ? 1.0 : 2.0 : 3) * (t0 * (i.texcoord.z - i.texcoord.w) / (i.texcoord.x - i.texcoord.y)), (float)(((i.texcoord1.z | (i.texcoord1.x & i.texcoord1.y)) ^ (i.texcoord1.w << 2)) + (i.texcoord1.y & ~i.texcoord1.x)), (float)(i.texcoord1.z * (i.texcoord1.x + i.texcoord1.y) % 5) + (i.texcoord.y < i.texcoord.x ? -abs(i.texcoord.z) : saturate(i.texcoord.w)));
}
