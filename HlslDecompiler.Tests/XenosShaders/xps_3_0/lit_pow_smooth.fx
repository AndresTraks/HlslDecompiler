float4 k;

float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	return pow(abs(texcoord), k.y) + float4(1, texcoord.x * (texcoord.x > 0 ? 1 : 0), (texcoord.x > 0 ? 1 : 0) * (texcoord.y > 0 ? 1 : 0) * pow(abs(texcoord.y), k.x), 1) + smoothstep(k.z, k.w, texcoord);
}
