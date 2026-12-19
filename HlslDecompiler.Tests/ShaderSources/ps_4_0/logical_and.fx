float a;
float b;

float4 main(float4 texcoord : TEXCOORD) : SV_Target
{
	return a < texcoord.x && texcoord.y < b ? texcoord : -texcoord;
}
