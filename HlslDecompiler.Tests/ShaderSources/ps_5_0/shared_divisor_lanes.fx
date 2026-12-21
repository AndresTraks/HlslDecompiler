float4 main(float4 texcoord : TEXCOORD) : SV_Target
{
	float t0 = dot(cross(texcoord.yzw, texcoord.zwx), texcoord.xyz);
	return float4(float3(dot(texcoord.xyz, texcoord.xyz), dot(texcoord.yzw, texcoord.xyz), dot(texcoord.zwx, texcoord.xyz)) / t0, t0);
}
