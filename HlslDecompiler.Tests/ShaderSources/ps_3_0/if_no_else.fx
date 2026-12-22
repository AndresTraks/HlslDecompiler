float threshold;

float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	return threshold >= texcoord.x ? texcoord : 2 * texcoord;
}
