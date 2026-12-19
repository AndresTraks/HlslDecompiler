float4 k;

float4 main(float4 texcoord : TEXCOORD) : SV_Target
{
	return clamp(texcoord, -k.z, k.z) + smoothstep(k.x, k.y, texcoord) + fmod(texcoord, k.w) + (float4)sign(texcoord) * length(texcoord.xy - k.xy);
}
