// Trener Ustawki - jezyk (polski / angielski) i licencja (2 darmowe Ustawki, potem kod)
// C# 5 (kompilator wbudowany w Windows). Plik zapisany w UTF-8.

using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace TrenerUstawki
{
    // J.T("polski", "english") - tekst w wybranym jezyku
    public static class J
    {
        private static bool? _en;
        private static string Plik { get { return Path.Combine(Pliki.Folder, "jezyk.txt"); } }

        public static bool EN
        {
            get
            {
                if (_en == null)
                {
                    try
                    {
                        if (File.Exists(Plik)) _en = File.ReadAllText(Plik).Trim() == "en";
                        else _en = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "pl";
                    }
                    catch (Exception) { _en = false; }
                }
                return _en.Value;
            }
        }

        public static void Ustaw(bool en)
        {
            _en = en;
            try { Directory.CreateDirectory(Pliki.Folder); File.WriteAllText(Plik, en ? "en" : "pl"); }
            catch (Exception) { }
        }

        public static string T(string pl, string en) { return EN ? en : pl; }
    }

    public static class Licencja
    {
        public const string Cena = "20 zł / $4.99";
        public const int DarmoweGry = 2;
        public const string StronaKupna = "https://trenerustawki.pl/#kup";
        private const string Sol = "TrenerUstawki-2026-licencja";

        // Pierwsze 16 znakow SHA-256 waznych kodow (samych kodow tu nie ma)
        private const string Hashe =
            "bbfd60b7e38c3e6c6197eece9a9373d91836d4ae6d8c27547d0d6248ca42df925f12899f86e48fed9af465c1636b37d03cb9844f908ce97d677cc679e2f2f56e" +
            "60cb3751f33e51def4dd249c5ad9505b4f6622ae4997217d49c2e4d6961e7a1e53721611058828c6a5ec4816eac338d03f8bb82f46f93c4cd53133552a39b774" +
            "d8d6fce5a8aceafbcc36db65b4c7d2a8504d39bceee5c859081f4df7d23bf73d3fe41ef1333bef0e216a59bf868bbd66d0d557dde531eef91c08e5a445cc7858" +
            "5ff4e1763f5668782ac86076bb30f61a6d01292c8f878f9ea4efc70acf6864704fb3573e3058d021f3e596cd889c98c20ccc30ac21cba8d376ac343ec79b47a2" +
            "fce81fa6881f5cf0c5ef2b2d2d8a370573834498659da1a3e4b2634c50f8a3604dbcbdccbecafe05373c489e3432139d2add3e2709c0dc15874be4239821555b" +
            "12f114baa9afd0ff2811806e9c2e115fa07c8632fb95faaa4d5a214ce6402f0b0555eea44e681ec8ff38363ef334bfbd992871c5dff82dcf8032baa15196316b" +
            "0607651f0e7b12c2a3fa3cb11e9a3385d05de0a069546689a93d991fcf571c4b73f9a866b07a70b72d4a1af4903235e4cc8b4fdad4a56553ebd3773b85f8c64e" +
            "8f34dee7d6d559783c209d7c71bbc2008a8be915879bcaedfccd502a1f3ff97fb9ac710419059d78072a4cbda6b0874a93426c1431e79633acf443385a05fa96" +
            "3a0c48c8dc72c9f653d684fc1916d19955c7cae6242412a56f16bdf98fbc98333c5e6a2204524cf2de27ae8eaea3841d469985979fc410a197d60f81c00b70da" +
            "15be60af6bb9e4df0bb24382a912458cde49545b8086e0a1f0b05f7a1e43b32aaffbef29e669ae603948c9b13cac7a1930b17e8ab5b4ba3ab9b9354a3e47412c" +
            "b5c9613a990932e15e796fa104311c5f33bb775d957a2ed00061e031de1d5231c6526ae56dd419e004b2b2ca8faa41721708244bbb8140b6e81a0f75dd5fa08a" +
            "ccd982185e38da5c5742a06aa70921cd69aed51845ea8b0376d5f8286c8e554ef05ae3eafac4f7e6a158745fa086566c626bfe664225d720f5836cd62f9e5cb4" +
            "facf1563d8aceaa47883090344719af43d8297b597598b726d69e54200a3ad732421f1c2adf6a2dea4d0bc83587123ad6cef2cf1f35c56846360b2a86bafbcc8" +
            "849e5322e3ce02d14f70e1c22dde563eecc6578590f22e3558311f630fb4a6ffdf4a3e7d4c0950a7d38420bd3873953821bb92579b5f1ab55d424f5bb33ccd29" +
            "d8ff97540a7ee56e2b8ee6a241408191ef0b4c6b63beca53f720f8fc06793170e97f00405238c0db7f1e5485252868bb24be85219998b0a9f951ca954bab5b1d" +
            "1f37bf671e539f61e8815a3c26aab96a9d52b90324b4095e7af05591d7c176372ce9e4547c82db3dbe338be51b59aaca1e6bd378628ac3dca2db848ac4a1dad4" +
            "cbfdb78d47bb6e84be03f3fe9f1e689e8757dd1bd7f14b48842f987189828e2e9e84c2be47a6985cbb3d6a41d668cb61cc0a029857e15dec9b3ea07e6efabdbe" +
            "be574e96492d953709f0045916fe6360db938be5a1d68218b5f7eae7679a7a8ff646ad5ad5d4a358a21fb13178f91852f60ba15458bd308c431095d1500513d1" +
            "864eda089ceee01d187d31267451c2963c512b88ac4303017279796cad3bb1d0a166c55821e369a9c6cf4d229ca81ed9c7968f4d086f1841ee822dbb5e38b84b" +
            "58c6022f93c94d75d5af4ddb20fcc9bcd6be27503b0fe7d05b0619f1f86cf814ee3448c8856871ca872b482e203ec9ec31226d23f37077044535af901a8f4284" +
            "9f5dc7857ca4583ef8f4f12cb6d517d4489847208989309dd951662a7b19daaa83385dd12438746dd718b302d935f41bd69c0a31d7afa0865d405728750031e0" +
            "6072fa67ec92f41dc10818e77e5dc8577bb99ddaf66ebc383f65e713c156102db372d17b2039df46b67c3ad18dad2fd124a19a55d0a2ebadf54353838247a62b" +
            "196b60e0d323a521f27c08e8e6f07128b44dfe46d948a2d58f6bdaccec204a47b3bb0665fad9201eacaf103c784024ec9b9a05855d311db3fc479588ac9963a7" +
            "141e9417af7cb110ab68d548d9c1e608d395cb2024d4f7b4d21703b53bda3c09460fab7a827703d7c63aab1716c14b3767f06f5298228a7ef5a7805b9b6cec0a" +
            "c5d5a63cbf988aaa4927959cc992bc40336f267459ecae333ace427791d5d5ded2fb09dbddbb3b617d818923007b00af2eed7db480781eae744412b87a23328e" +
            "7018eaf3d336c7135da0153c65b3184e70b68cd4cefd6c09efbeb1eafdb01b4569a7032a0b39ac6f4bf77eef963bafb777368bcbb7a3a574e56bdb9f9fcdd99f" +
            "c1a88e8fa8785097d5999110a3e8c17bf9bca18ad8103e891e45f7970b6ae9b29cb8c1558533ca4159f13ad20ebe94f8476d85dae207b04ce3db87b04551e8e3" +
            "1c6419b8ecf06fb6fbaa1a54200eb26ba0bd01b70cf0971a5cbb7d5ee9826f0a1fbb549d692ce0655a561815c88fbc447c2329079baaf21bef987423ef09acc8" +
            "c02fd29a556a5a58025e9bf602274d3cb90a07fcb8ba97ff02e843635d937ff6cb78c9ed95d0c98bb749e3d6305c6d58c5e1ecbb8b2b162a411ef673d65254aa" +
            "47615e6f0e03a4a07fc946425616cc85e6a60de259aab4392fd286d728264d49d118ee517190463f6f5283fe1c14925a9be63bb032eca64ae245e7e15fe29767" +
            "8d7f7fc828b422bbde5c6cd0aed752cc6458bd076479971a1307b6c3fbe824ffaf1969c854e28ab7afd354a6276bcc5e48b45ea33e68f1d528b53b9d267b7b22" +
            "514ed5b430ccd12bf1e24c9e62bd93f8693f3b5293a950347724388468e7c9a8d2d2233e6e36dfe697028c51d9477c4e9dd1c189199fa96716919e553603eee6" +
            "33b725c03eb10683145cc13af72922221f86fdb98734e4fb9fbf7aae39f1ebc8eeb152e0ac5044f97d3d302ff0b05493c56da43de541868d9d8c2eb212c09dc8" +
            "855c403b14bce383333d628313e6b8f232a3c94f3184461d8e2ebe75c5629659001636aaed2196eab540f2613442a4711b2b02247e40c64604c81c3202bbc48a" +
            "a8b6b4009a3b233bd092869a9995c38bfeb0c3fd69f3b19e5fa716c973bb7944612ed63cb35e7dc236c3d6980c0312f94f9943e4c7e98cc23cbcd59cca301432" +
            "1b522370a0849950ad7157348a08700f8c4cf34c82dfe5eb3d8eacebac6e8ee3cfc50e037913b2db0f8306adfea9198fa06dc285080b0ab342535fc789f6e429" +
            "78a68b1683433023950b20c6eab428d4242b5ff391f51df7c3b44b4dd6fe52f59773af213be70a056211c33480656873fb30364938884134b98e401f80972e4e" +
            "0cae5744ac5a70d300626bac206e44abef470c7eda248fa732be23ad3b17a34543bed95c9d8336f331843681f6907aef07c638da220c9c846360449b9876d018" +
            "4f9d3e4f5c285e17cffce0ace4e6ebc2a438441ff43f843a4b404a89de41e6160611300ac96a5327014c93d866b62b13844fbfa9812d9e167ac783bd50ab67d1" +
            "720f10c386589ab0c3448aa3f6bcdce1e6afe0fddb537472d87cc1d3c35e94452c4a9cb101787e728119161cc34872c2e95f5f1254e9443d6515617e5b72d78c" +
            "9a1eb660788cae65d590c55a2ab89067134b327ae87ebe52498407b0589fe7397fddab486facddb4f5933cd6bf4679adaf0eb9822121a9a95264660a4214ae36" +
            "e3db4d24395e9f52e6edd4db3c70f5d3efbce7c4c7b6b0362595938f883c4396c20011b6b12b3eb3766700ba03e1de5044add01d36b12b878903ad3ea98a7c35" +
            "f5c024fab1269ba7e13deee8729dc5fecafa5cc523bc7ba20b1551d5cadbb5be31a81cc36914d4cd0ad75c2b895b82336d3ac126c45f46516f55d0cb5e56a404" +
            "eb66682dd6a69a7e07d0df2e93232af999e5edce786fb431451eeb2bcc974995091adf7780ae63aad06a3d5d11c3db7c8209c3f26893920fed095d97d79b068b" +
            "64f81d7b43643564b965140e012bf79fc52c2f2305575a7460c90d004a38f40b0318626864f4c8878d37803ca51bfe8da6c93b875e728c2a8c6872e72e4b388a" +
            "8597b895d242cb9ca913f795c945aae351debba5bd8e9233b7c73c75ea69728e4ed5f608267416202caf55b8e5d5d1376c03f4ab2b6d8d2eae49751508ba7741" +
            "2f6760ea23b4bf4679a2a9d30134b61a0b9f4afb79616d413a6f3febbf1c21494748afc61cef39e8fe9f87fbf4e45e3e39397b34a1cbf7808eea041f98805a0b" +
            "3718fb76cb2fd123a193b42b68d596e4620289a63d901d4f366b7f9d6320c6fee608a647cd2ff4544e9b3806663572c9cbd977217552016ace0e72eb3a2ff6e1" +
            "e67b9cdae6b2f2deea9dc52fa620c5aaccdcb186e13ddc45c1bbda7888b9e7a0752faf493c2f4050e112bb75933ad3fe01c60685f0b9bd89462a1431098084f8" +
            "b8b0e2146a03f5d865cb5638fc0227c44eab477203a45a49306d806f094befe19138d4474d1d6f9b64123878521f076a003471c32351fb9085f4c0b1dae71f94" +
            "0c0704a9dd02ce0aac64489d8408b8f7151a25c6e36940471305d4491cdef164c7d26e57b3f34f7f40eea06d4771eee04082fd3ecccb9dced1433e7a67b0a28c" +
            "423216142604e8619a21b08df9783df40e83c629e3f545c379337c8b9a70ff4fe4fafee7cb9ff0b0f8a4eab06f0102779d52cbaf272c6e5aa0de00146a98fe62" +
            "dc270f5c869c697556eba7e7664c48731a2526754f509b8cb7237e3abe74e9c42c4d9cf67b6f4a660736f659664301c21c5f5908d29c4623bcf06ebe872c1cb6" +
            "ebca9f71a16b4d280ed6ce9f39c4c71b58de5628ecbe371e3178426200d6daa0d905f524eb7ff2985069e15df40f6c8fb7bdaa90ffd5689248ae3e49365cb3f0" +
            "dcea5213d1dca8ae9236a50791756094b5128e4bb8b199e1708753b7d63b144a6c1e4efb2051e21b113fc57ba6edf433ac9dbeda882030528b5c0bcb7aef862d" +
            "8160adb217ff46e5f222675b3e8a7305cb87c3395fa604a398549bbf787f1a39a4f1dc2eb8dbe2903260bfa310336f33d911bd6ec882b9e20930cc698c1a1004" +
            "7b185d01d7d3113cbb5d9a896b3a4134cd15dc6fb56bd793102a798688d7a705d0f97ab468029a9fffc1760711a368fedab848fa83b9655ac169a60aaf21e03b" +
            "245e3953feba3013f1678bb41935ff59326d3ec08132af631b807dc904ea955313f91703fd8861734a46872d3f4e50fad4c4e944adacdbd4f242f0c00532a4c7" +
            "db2d0eba7780fbefd53544038a0feb8d15d1ab10ae9c1aab99905b13df04cb7ccd5ca990ed331f20c78de1f03bfbe036aacd619eabecfbdcc18840f53c6ce59f" +
            "e5ec04c367471577ebcb1b9b3526f58dc78f42d76992cc6e74b58e35b529ea59fdd3ba38eb6d9b23bb39e258790657894a1841cdd236ff66a455a32764eded50" +
            "cad9c6514887b3ae40252e69ebb080deda3e5233bd1be7ea481af17d0988a6e476059fdb5bec7c05ad3950e4451126e34eb2d7b10e2af4299c274e71c4301903" +
            "3446cceb164741a086f33881dd2756ceb8e67e186f5145206731c865551e91d2c572c705d9cae664938510313d9e059d0aba9e0d9e864de39604ee0a7334e24e" +
            "95fa985f026a6de9a8820d874cdcb87a74f4da31292e212e825a221ea626a2cc8c050c63a01a3ca0ba9c6bf8942c667199fbbb681389dbbc22a17e05a34b7951" +
            "19e986fdebe91e95772a7bae771f02e11d3a71d361a32146f2c000ad9fd08c0aaab9e0d509aed77702b469e43543c38f6a59754e8a724a775448e8a145c10b89" +
            "9a320b8f62173ec9fdfe773ffde05163afd50ef589a4622579a0099e454c6b92e90aaf59577ddeb23066f42d8e26793cb7144c3d60edc20a63f2dd01b84d491c" +
            "fd71c5dfa5dc817db3de57d9963f45bd00d667de3bc44a617273d2010fef766f9c34e1697060c640ecb977811aa6e751afe9b20b38798c15affee1d9d2360138" +
            "49acc3db9fae43ec596ae047ded89c4621bb5b5cc2755b4c34ccfaa66242923adfd9e3f67d991ea137709ecba3d34e446c195f3922c4662f5ff7e4596fc5f8bf" +
            "ad6eba38d3087b97e0e6a49068822d99e9d537362d1740f08d330a49726038a65191a6bad6967b10934d3ed9865138ed3152e79ba5655b559c27f1f1d3bec7fb" +
            "3fdfc3ff4e9a703bb39c4fb4c558f1eb60f2b5c812259a2612c5f5167c9f50fde1b2c44205cea1e623e7476ac91e71c63c7eba513e0b7b639882d45835a2ceba" +
            "f72eeeb23906d5c454d18af658ff10cf7e8c735b38e2db2590448f47dc288b2421b5afaf65aa6589711c9ef65e780b9c3b3348a8554f5a1f4f8493bafa86eb75" +
            "9a5a685ea8e60d113023ed6a3d2fd0aee3c1c27526c93be2e48af2f08ad2e51b7b351ea6ae2b45c99d0f431afe1011b59bcf69a1cdf4b562df16ac9cd89583e3" +
            "cb87912ca2a55eae9f1156eb30d7c1791567a04c029d700e74137dd877a2e0b869dd3c9fac21698dd1288eee9efbb1430fb5471bc39a970d5435315a4117abb8" +
            "8e774e57f0012a66b1d2616b667eaded41b00ec01281ff1e8a1cb81b3d5cfbffaa9376f4032aa5589ab52f89f47248b9a807fe88b60b785643888d7758efe0ab" +
            "2f8eaa2457fb997ced6ec05ade67e86b7012aaceebb23ed7a93f52a0a6a9f588e2c6e5f01d5dc8ef66e73ea9abc80e54fbeade543efdfa01e139d8707af46bfb" +
            "2af9bfc8b42bc6e1b40c45fa1145c9282db53f5095d90425050166fbe49c17fbcc1f943f664fa09b240c39800c33fba1a454faf7fde0c08ce8d22b8237c3e088" +
            "bef4d5ca230239852d722b9599942b2dcf7c388d339b0fdda556c165473f2e74bae53e4084859436245419d5fd1d926abf3de6939c827a952d557b30733325b3" +
            "092add2aedadf8f351b96db273ceb8e63dbb23370e7a4b8e7937e8046df38999bc541a377a614e13e4bc150fda502381f863e9f6cac5cd6e9a2b6a8c08fa0427" +
            "e59f8309518d0de161c205cddbfa71050d8217183c8e191597a2c7a15161cc567a8ad2f4fd13a0e78ae819151cd941f4aec5b0d5b61d42dfbb7174710f22e28a" +
            "58176c3d3826ff2c743ad215f48c5ad16d95beaf74f278e6418876b774c2f255a54f6d396aa08d4d5117870cd35f6a7740b6b67ea753233311698ddeeba59858" +
            "faeff5594e70785c948f03cfaf164ab1e240bc0e36e7d8b9114c36369f1542c74d601f7f308f9157b21aebcaeb0cf7dea8e618039e7b49fcd27dbe7d146b1fbc" +
            "fde6de9474d6742e877441f63f1144e2c5cc4e7918fe6aaaa27892dc362ed07bf6eeb4341d9040b6bf9c310d4f911a9fd70bc7ab8c2ba45f834362e6649495e1" +
            "732fdedb55ec90f636b043ff7ddadc8c17fa34fd1bae23d365c723cd2bf486b5fb3bbf27b8e43d15b0a1df8e463db1af69d39f6b1c48376299abc28d253528a1" +
            "4fa3ed0858eab8a350b9e2fa97232661662d2954a5e3ce14d762ba906bf4b2269812a98d987a34cb882fb9e7adac32d5d69f24510760d2275e82e5c3c9b7a3de" +
            "d0d911a554399eca8d13ea5c807b1283cbe5cecb5cf4d2655d5d37c1126a88c83660975f4673c31cd8988ea939aef0ae5fbe79216c81769207ebe029dd1aa40f" +
            "2278cf9e0132e8659b0cebd7d7e989d439ac3b89cd1e80f0957c2903b1eedc4ba2d24071a1be3326b7b244f6dcc255d3bda5e424dbce9364af0fd9a8760f2667" +
            "6c6f0ad8eb4d8290d23c65e0d7a4ea2c1104bcd7273fc61897906a6cc94918c6fb30a767674acef72ec47f5428a55f1e90a92a6e60531e564ee2be20924a8c54" +
            "14b66b04164724bf471bb2e5e1b2fa3f5142be87af37bbcdf1234df0ba40c09a9d792661f7f3b920ce3b10694886c8d686b366f7c7947996b54ce4bd449e93ab" +
            "004b0057e354b73f16a54b6c1ceecff5cd3462dc671f542d62d34ffac9712d8c2d7dbc03831968f60b621d77f826bdc27914d9778f85f1a2d9e98743c36b70a7" +
            "89cfee8729bc4b5221aa734a21895db38b96ff321433f269db278352c3996407bc162209cb158572876fd448535287f626c0d73583188f8ce6748e6e0e2a29ed" +
            "23b18a375ab36c327b71d2956c880c8eb3d2814f5435bd1ea1c1eab86a35bd2d72ca992261b20110986db968002c604658c1ba88e35ec234790b16519edfbe0b" +
            "bc0d1b233707394f59d8d6903395845be134d90d36e9913646772c56e1a8ac084cebc8be1920ca7eb2078670ba78e14431a9f5ddde452e32a1942b22dd82a7e6" +
            "d3bbeaeadd84ad1e2f058e9093ece51b5026821fd9322363057f1501b71aa8e77fef983feaf97ab74de7cfcb1b5c46358c42cfd4fb74802df3387c9aded87076" +
            "16dd6d8a54ffb4736ecfdbb1fccf7d1ace9b692f9724bd1da1d1f0ef1f3793d5ca09ab70dd1b5e3e79cd58af18b6a61ba14132be5ef30d98f204329d45547c26" +
            "c355d4027a945396c2b9b12737edfd6750ed3979be31b063b4cd50bbdc2056e3063081e2de613b65b37526994ea41aeed53dd7adbd6fe40f05e0cbc2f2144fad" +
            "2e0295ba02016a52ad78d020bb2f815e315bc939d11a854e824461838bc71896a8f59641c5ee23632f841e5f5a3865ca84c3b185657bc146274bbe6cf3ce70a7" +
            "1c4620b5c97ed3255a0ce23f4019e116c1fbfdaa9c17aaf4d963487c8017660f27af4f4135cff570e8cbfae28b8cf1fdd6216a05a8887dc3aa949eefca1645a1" +
            "2da78eaf6f1f96c69d74a6c8402de4dd377cb31566517f6a3ced053153dbd324c140e6c53009e79a410cf419ce3a1b33b2f1c29a1b164e853172b13878cebbc8" +
            "62d92308a9035e08a3f80172581bf1331e01ad25122eed229e297837bc9683650cf2abefa65718e7fdbc4905bef587d900d7034f9b44a1e315f1f37a0029238f" +
            "6fe2ed120db47d942c587dc20347db0671802d5957e5b0154028425c691d120440a0a694e73242a852e117b7d0cc00d9ac5441d27e71e2999f9526510b4cf69b" +
            "67f7f95f5cf0197582e518f48ab2b6d013a873fd40dfe3dc47989f32967954b715f31facfb7ef79dd329fe41829cf32b7dd6f5af59219e5c39424b895e9de2d8" +
            "02ef25f6d6097761f46f53bcc758530ee0d0ef4cdb372d6df5b9c9c06f781eac9c58ef34abb1a9ec18879e94803bf5ceda38f45320414049af794c4586f6042f" +
            "f47b1fc247246b36b28b325345d66f8e270da6da30243009ffc4fc5514337538bc1c57ac582e7dd7942752d8154250ae2a60b98938d4e6ef6747f0a877bed08f" +
            "b8db8a7ada4a66c24873c8102d13266e9395f43041c5098d30de7396c46d4fcd8a4380ee27454be3d7fea2b832fa5a8df6efd15d40b54fb492c15558e6da69a7" +
            "ae409e3f1a791fc186113cd0c237fb30a6b748d42ca147628e92aa0b69f5e1024f23d80a906166736589807030f4b4d7f5a09bceecfec798c705d9e7a6415ffe" +
            "c8e3fb36744c4929ae8876e7118da9b344afbb9335c5af1e93381fdf9eaee3cfcbfd268de61a5e0034620f042783a5556b3360064f73cb4aa4b2da73151a31e6" +
            "e98ea50053786dd62cf2ec008547acfd79bbaff3e001c5ac9fdd794680bd9d615955a72c22d124231f83eb0036e8e881a176060f1217ac1f9f52bf1917f2ed0b" +
            "ad011104341250969467064d5f62f22cff903ab857dc643a61a373dce6acff8417f60ecf711c719f66bdd480ebec09973c2cf08c53d84894c3705e2fbf2274ea" +
            "2899378f459ff49110d575de5ce973a00b0a23efb6ba1489397a9dc62ff8d7a8cbce1149f4aae84a7aab539e82486c2e53ac7f0076cde81a46f68aff1a65a475" +
            "d0422453cbf88eabf7bebd177c54237dc80b849a6725ef4f69c7ffa1722e5a6c593ddf1bbbbb9f27ab7e99529226c0386370b6265ee152d69aeef430a47ef796" +
            "b0ebbfc86c06d137d37790fd949d73cbbbe025e6e1f84072a9036a1993a2c085eec343a87784a07347ab5a3544c0c4698687022f5304c9779dad017e27d28021" +
            "0190aa8e605c5b4acb2a551c343568e7177b0c7d7803f7d08b4d22267b64868b481cca96b99ad0f5ade29105639122c970a2afdcdb40fffeb9fa1dcd25acc9d4" +
            "4b687d5f1754a8ea31cfc0c2d9532a015acb09fa6ad089c331a8f4efc6910ea9b3f7a5fdc45577e31842d1100e2578948ba0b20026e43f957881b076f4d006c0" +
            "6a15d01fab7289bf677e55dc91d1bf6a94df272b6324dc3c6d32d63420061ec695ec7314b5b398fd6ab609fbd50753ef8fee3ecc44ceb479f6ed4a94b555f657" +
            "7e660516aef130feb564378fa9dece09f2e643b9833c2032d7f2f44b4489a55c1d7ff95b9a692a67209eb3814c5d565b9abef6586acbac05e9273bbb8b60643f" +
            "d10ad700a86db1d333fd868b16c895c17f6944ba6534489674d43ead42810b7f0bb57f1bc6e3d2474fe9fbc35a4b858bef38034c559db35f0bbd6c298db0db75" +
            "cc5737329e6b9c4bedce3c2549d9419627275966a93da86b03e68206d56519021efe9290d33d8df32b2e946f1b63e4008f2f0c11cfc216812e5495a8db77f0e2" +
            "123ee83abd79156017db97571a6f50fa49473139fab911f6cba7b6ebe552e1883d0247ab2082a06ae94652b417e2e62f52b67b506128f2d6d47619b068e4eff8" +
            "3d6c04f13c4a2bf8fa8cc21600dc3575f26cb240040c3fc3200003aa25e245cd4bdb803fbd92d1d7ddcbb54778a651e1d640b90f0ca8fb30cfeb6a8dafc58ac4" +
            "9cfed90877d94085d949e72fda5642f69a45455c7c17999fc17fe0814a091e37b5aad5fc5e91d8b955b7d3c05ad103bdd3a7e5624441ad59a4bd2a016c48c7f7" +
            "98e8a391b7a8dafa0c0c65145de1dc39f369a710c00e7646585e7a5eed49f2e211217f01a496dec1a6f54793b3b23c5863ee3229dc86f1a6027655e80d88bba6" +
            "ef5ea0e5fa903a7e0a090a2416d4469beab7f2edc39d46bdb48b0be694198bfb6bef6fcc697d8bdcc2b507dbfde8356c386b782acf01823d9456022e35cbff43" +
            "3adcac87cf3b77f65b2931d1465a7172491bcefe685e189dc2d51241599098206c2f9371196f6861b7863557aea3989f44dbc6674f6f0c46592c59d8916befd2" +
            "6d1fb2423cd4ab22d7d485ed312ac290109705dc275acdddf0d5b9ff4f4992e3336e90d2e08614af843225c49d16810aea132aa6ce801cf24006e7289daaa5e8" +
            "c9a412a78a76cd7501064676fdb53e0f792a47a1b9d0a516c392ba264e9ac22c6440e74c804a4a57026bde07be2849b0b79ebff6906b483878a7ae9c2871a0a9" +
            "014d947d712d45a8fa0c2c72da2453b42fdd4ddc7f94b92b2a7f7f2edd1cb3e62921df3ee349f0f2ad3f65ec641ee823e0ff6c1c83cb5d3e4a01aaa973827d14";

        private static string PlikLicencji { get { return Path.Combine(Pliki.Folder, "licencja.txt"); } }
        private static string PlikProby { get { return Path.Combine(Pliki.Folder, "proba.txt"); } }

        private static DateTime _sprawdzono = DateTime.MinValue;
        private static bool _aktywna, _zablokowane;
        private static int _uzyte;

        private static string Hash(string tekst)
        {
            using (var sha = SHA256.Create())
            {
                var b = sha.ComputeHash(Encoding.UTF8.GetBytes(tekst));
                var sb = new StringBuilder();
                foreach (var x in b) sb.Append(x.ToString("x2"));
                return sb.ToString();
            }
        }

        private static string Normalizuj(string kod)
        {
            var sb = new StringBuilder();
            foreach (char c in (kod ?? "").ToUpperInvariant())
                if (char.IsLetterOrDigit(c)) sb.Append(c);
            return sb.ToString();
        }

        public static bool KodPoprawny(string kod)
        {
            string n = Normalizuj(kod);
            if (n.Length != 14 || !n.StartsWith("TU")) return false;
            string h = Hash(Sol + n).Substring(0, 16);
            for (int i = 0; i + 16 <= Hashe.Length; i += 16)
                if (string.CompareOrdinal(Hashe, i, h, 0, 16) == 0)
                    return true;
            return false;
        }

        // Znacznik dla pierwszych uzytkownikow (graja od przed wprowadzeniem licencji) - przypisany do komputera
        private static string ZnacznikZalozyciela()
        {
            return "Z:" + Hash(Sol + "|zalozyciel|" + Environment.MachineName + "|" + Environment.UserName).Substring(0, 24);
        }

        private static void Sprawdz()
        {
            if ((DateTime.Now - _sprawdzono).TotalSeconds < 10) return;
            _sprawdzono = DateTime.Now;
            try
            {
                Directory.CreateDirectory(Pliki.Folder);
                int gry = Historia.Wczytaj().Count;
                if (!File.Exists(PlikProby))
                {
                    // Pierwsze uruchomienie z licencja: kto ma juz gry w historii, dostaje pelna wersje za darmo
                    if (gry > DarmoweGry && !File.Exists(PlikLicencji))
                        File.WriteAllText(PlikLicencji, ZnacznikZalozyciela());
                    File.WriteAllText(PlikProby, gry.ToString());
                }
                int start;
                int.TryParse(File.ReadAllText(PlikProby).Trim(), out start);
                _uzyte = Math.Max(0, gry - start);
                string lic = File.Exists(PlikLicencji) ? File.ReadAllText(PlikLicencji).Trim() : "";
                _aktywna = lic == ZnacznikZalozyciela() || KodPoprawny(lic);
                _zablokowane = !_aktywna && _uzyte >= DarmoweGry;
            }
            catch (Exception ex)
            {
                Pliki.Loguj("Licencja: " + ex.Message);
            }
        }

        public static bool Aktywna { get { Sprawdz(); return _aktywna; } }
        public static bool Zablokowane { get { Sprawdz(); return _zablokowane; } }
        public static int PozostaloDarmowych { get { Sprawdz(); return Math.Max(0, DarmoweGry - _uzyte); } }

        private static string PlikAktywacji { get { return Path.Combine(Pliki.Folder, "aktywacja.txt"); } }

        // Identyfikator tego komputera (bez danych osobowych - tylko skrot)
        public static string IdKomputera()
        {
            return "K:" + Hash(Sol + "|maszyna|" + Environment.MachineName + "|" + Environment.UserName).Substring(0, 24);
        }

        // Wynik aktywacji: "ok", "zly_kod", "limit", "zwrocony", "offline" (bez internetu - kod przyjety, potwierdzimy pozniej)
        public static string Aktywuj(string kod)
        {
            if (!KodPoprawny(kod)) return "zly_kod";
            string n = Normalizuj(kod);
            string wynik = "offline";
            try
            {
                var odp = Serwer.Wyslij("/aktywuj", new System.Collections.Generic.Dictionary<string, object>
                {
                    { "kod", n }, { "maszyna", IdKomputera() }, { "wersja", Aktualizacje.Wersja }
                }, 10000);
                wynik = Serwer.Ok(odp) ? "ok" : Serwer.Powod(odp);
                if (wynik == "limit_zapytan") wynik = "offline";
            }
            catch (Exception ex)
            {
                Pliki.Loguj("Aktywacja (serwer): " + ex.Message);
            }
            if (wynik != "ok" && wynik != "offline") return wynik;
            try
            {
                Directory.CreateDirectory(Pliki.Folder);
                File.WriteAllText(PlikLicencji, n);
                if (wynik == "ok") File.WriteAllText(PlikAktywacji, n + "|" + DateTime.Now.ToString("yyyy-MM-dd"));
            }
            catch (Exception) { return "blad"; }
            _sprawdzono = DateTime.MinValue;
            return wynik;
        }

        // Po starcie: potwierdza kod na serwerze, jesli nie byl potwierdzony albo minal tydzien.
        // Kod zwrocony (zwrot pieniedzy) albo uzyty na zbyt wielu komputerach przestaje dzialac.
        public static void PotwierdzWTle()
        {
            var w = new System.Threading.Thread(() =>
            {
                try
                {
                    string lic = File.Exists(PlikLicencji) ? File.ReadAllText(PlikLicencji).Trim() : "";
                    if (!KodPoprawny(lic)) return;   // brak kodu albo znacznik zalozyciela
                    string akt = File.Exists(PlikAktywacji) ? File.ReadAllText(PlikAktywacji).Trim() : "";
                    var cz = akt.Split('|');
                    DateTime kiedy;
                    if (cz.Length == 2 && cz[0] == lic && DateTime.TryParse(cz[1], out kiedy) && (DateTime.Now - kiedy).TotalDays < 7)
                        return;
                    var odp = Serwer.Wyslij("/aktywuj", new System.Collections.Generic.Dictionary<string, object>
                    {
                        { "kod", lic }, { "maszyna", IdKomputera() }, { "wersja", Aktualizacje.Wersja }
                    }, 15000);
                    string powod = Serwer.Ok(odp) ? "ok" : Serwer.Powod(odp);
                    if (powod == "ok")
                        File.WriteAllText(PlikAktywacji, lic + "|" + DateTime.Now.ToString("yyyy-MM-dd"));
                    else if (powod == "zwrocony" || powod == "limit" || powod == "zly_kod")
                    {
                        Pliki.Loguj("Licencja wycofana przez serwer: " + powod);
                        File.Delete(PlikLicencji);
                        try { File.Delete(PlikAktywacji); } catch (Exception) { }
                        _sprawdzono = DateTime.MinValue;
                    }
                }
                catch (Exception ex)
                {
                    Pliki.Loguj("Licencja (potwierdzenie): " + ex.Message);
                }
            }) { IsBackground = true };
            w.Start();
        }

        public static void OtworzStroneKupna()
        {
            try { System.Diagnostics.Process.Start(StronaKupna); }
            catch (Exception ex) { Pliki.Loguj("Strona kupna: " + ex.Message); }
        }

        // Okno wpisania kodu
        public static void PokazOkno()
        {
            var w = new Window
            {
                Title = "Trener Ustawki", WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent,
                SizeToContent = SizeToContent.WidthAndHeight, WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Topmost = true, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = true
            };
            var sp = new StackPanel { Width = 420 };
            sp.Children.Add(Styl.Tytul(J.T("Pełna wersja Trenera", "Trener full version"), null));
            sp.Children.Add(new TextBlock
            {
                Text = Aktywna
                    ? J.T("Masz pełną wersję. Dziękujemy!", "You have the full version. Thank you!")
                    : J.T("Darmowy okres próbny to " + DarmoweGry + " Ustawki. Pełna wersja kosztuje " + Cena + " jednorazowo – bez abonamentu, z aktualizacjami.",
                          "The free trial is " + DarmoweGry + " Battlegrounds games. The full version costs " + Cena + " once – no subscription, updates included."),
                Foreground = Styl.Bialy, FontFamily = Styl.Tekstowa, FontSize = 13.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 12)
            });
            var pole = new TextBox
            {
                FontFamily = new FontFamily("Consolas"), FontSize = 18, Padding = new Thickness(8, 6, 8, 6), CharacterCasing = CharacterCasing.Upper,
                Background = Styl.TloKafelka, Foreground = Styl.Zloty, BorderBrush = new SolidColorBrush(Color.FromArgb(150, 201, 162, 39)),
                CaretBrush = Styl.Zloty, MaxLength = 20, ToolTip = "TU-XXXX-XXXX-XXXX"
            };
            var info = new TextBlock { Foreground = Styl.Szary, FontFamily = Styl.Tekstowa, FontSize = 12.5, Margin = new Thickness(0, 6, 0, 0), TextWrapping = TextWrapping.Wrap,
                                       Text = J.T("Wpisz kod w formacie TU-XXXX-XXXX-XXXX.", "Enter the code in the format TU-XXXX-XXXX-XXXX.") };
            if (!Aktywna)
            {
                sp.Children.Add(pole);
                sp.Children.Add(info);
            }
            var przyciski = new WrapPanel { Margin = new Thickness(0, 14, 0, 0), HorizontalAlignment = HorizontalAlignment.Right };
            Func<string, Brush, Brush, Button> przycisk = (t, tlo, kolor) => new Button
            {
                Content = t, Padding = new Thickness(16, 7, 16, 7), Margin = new Thickness(8, 0, 0, 0), FontFamily = Styl.Tekstowa, FontWeight = FontWeights.SemiBold,
                FontSize = 13.5, Background = tlo, Foreground = kolor, BorderThickness = new Thickness(0), Cursor = Cursors.Hand
            };
            var zamknij = przycisk(J.T("Zamknij", "Close"), Styl.TloKafelka, Styl.Bialy);
            zamknij.Click += delegate { w.Close(); };
            if (!Aktywna)
            {
                var kup = przycisk(J.T("Kup kod", "Buy a code"), Styl.TloKafelka, Styl.Zloty);
                kup.Click += delegate { OtworzStroneKupna(); };
                var aktywuj = przycisk(J.T("Aktywuj", "Activate"), Styl.Zloty, Brushes.Black);
                aktywuj.Click += delegate
                {
                    aktywuj.IsEnabled = false;
                    info.Text = J.T("Sprawdzam kod…", "Checking the code…");
                    info.Foreground = Styl.Szary;
                    string kod = pole.Text;
                    var watek = new System.Threading.Thread(() =>
                    {
                        string wynik = Aktywuj(kod);
                        w.Dispatcher.BeginInvoke(new Action(() =>
                        {
                            aktywuj.IsEnabled = true;
                            if (wynik == "ok" || wynik == "offline")
                            {
                                MessageBox.Show(J.T("Gotowe! Pełna wersja Trenera jest aktywna. Miłej gry!", "Done! Trener full version is active. Have fun!"), "Trener Ustawki");
                                w.Close();
                                return;
                            }
                            info.Foreground = Styl.Czerwony;
                            if (wynik == "limit")
                                info.Text = J.T("Ten kod jest już aktywny na 3 komputerach. Jeśli zmieniłeś komputer, napisz na kontakt@trenerustawki.pl – odblokujemy go.",
                                                "This code is already active on 3 PCs. If you changed your PC, write to kontakt@trenerustawki.pl and we'll unlock it.");
                            else if (wynik == "zwrocony")
                                info.Text = J.T("Ten kod został unieważniony (zwrot pieniędzy).", "This code has been cancelled (refunded).");
                            else
                                info.Text = J.T("Ten kod jest nieprawidłowy. Sprawdź, czy przepisałeś go dokładnie.", "This code is not valid. Check that you typed it exactly.");
                        }));
                    }) { IsBackground = true };
                    watek.Start();
                };
                pole.KeyDown += (s, e) => { if (e.Key == Key.Enter) aktywuj.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); };
                przyciski.Children.Add(kup);
                przyciski.Children.Add(aktywuj);
            }
            przyciski.Children.Add(zamknij);
            sp.Children.Add(przyciski);
            var ramka = Styl.Ramka(sp, new Thickness(20, 14, 20, 16));
            ramka.MouseLeftButtonDown += (s, e) => { try { w.DragMove(); } catch (Exception) { } };
            w.Content = ramka;
            w.Loaded += delegate { pole.Focus(); };
            w.Show();
            w.Activate();
        }
    }
}
