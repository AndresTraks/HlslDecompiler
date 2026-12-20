float4 k;
float3 n;

float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	return float4(dot(k, texcoord) + normalize(texcoord).x, dot(n, texcoord.xyz) + normalize(texcoord).y, length(texcoord.xy) + normalize(texcoord).z, distance(texcoord.zxy, n.zxy) + normalize(texcoord).w);
}
