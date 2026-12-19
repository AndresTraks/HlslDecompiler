struct PS_IN
{
	float4 texcoord : TEXCOORD;
	nointerpolation uint idx : IDX;
};

float4 main(PS_IN i) : SV_Target
{
	return float4(i.texcoord.y + (i.idx ? -i.texcoord.x : i.texcoord.x), i.idx ? -i.texcoord.yzw : i.texcoord.yzw);
}
