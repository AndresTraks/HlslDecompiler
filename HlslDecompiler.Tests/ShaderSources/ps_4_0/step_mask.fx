float4 k;

float4 main(float4 texcoord : TEXCOORD) : SV_Target
{
	return clamp(texcoord, k.z, k.w) + smoothstep(k.x, k.y, texcoord) + (float4)sign(texcoord - k) + fmod(texcoord, -k.x) + step(k.y, texcoord) + lerp(k, texcoord, k.w);
}
