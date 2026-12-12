using DoWhatta.Platform.Entities;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace DoWhatta.API.Studio.Publishing.Models
{
    public class ApplicationContextSnapshotPayload
    {
        public Product? Product { get; set; }

        public List<ProductFeature> Features { get; set; } = new();

        public List<FeaturePage> Pages { get; set; } = new();

        public List<PageSection> Sections { get; set; } = new();

        public List<PageField> Fields { get; set; } = new();

        public List<ProductNavigation> Navigation { get; set; } = new();

        public List<EntityMetaModel> Entities { get; set; } = new();

        public List<EntityPropertyMetaModel> EntityProperties { get; set; } = new();

        /// <summary>Product roles. Absent from payloads published before roles existed.</summary>
        public List<ProductRole> Roles { get; set; } = new();

        /// <summary>Features and pages each role may open.</summary>
        public List<ProductRoleAccess> RoleAccess { get; set; } = new();

        /// <summary>
        /// Version, content hash and runtime requirement of this payload. Added at publish; absent from payloads
        /// published before manifests existed. Readers that do not know it ignore it.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public SnapshotManifest? Manifest { get; set; }
    }
}
